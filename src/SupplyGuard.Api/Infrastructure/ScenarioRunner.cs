using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Azure;
using Azure.Core;
using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Blobs.Specialized;
using SupplyGuard.Core;

namespace SupplyGuard.Api.Infrastructure;

public sealed class ScenarioRunner(IConfiguration config, IOperationalDataSource baseline,
    IHttpClientFactory clients, ILogger<ScenarioRunner> logger) : IScenarioCompute
{
    private const string Prefix = "simulations/runs/";
    private const string Workspace = "20eee20c-3de0-4ff4-9e49-fa97788979cf";
    private const string Capacity = "/subscriptions/837e8181-490b-4b26-88de-1e3a895924e0/resourceGroups/rg-supplyguard-dev-def4/providers/Microsoft.Fabric/capacities/fabsgdevdef4";
    private readonly DefaultAzureCredential credential = new();
    private BlobContainerClient Container => new(new Uri("https://stsglakedevdef4.blob.core.windows.net/fabric-serving"), credential);
    public bool Connected => config.GetValue<bool>("ScenarioRunner:PermissionsValidated") &&
        Guid.TryParse(config["ScenarioRunner:NotebookId"], out var notebook) &&
        notebook != Guid.Parse("104326f7-54e8-4bd5-8e79-f8cc78375884") &&
        Uri.TryCreate(config["Workflow:FunctionUrl"], UriKind.Absolute, out var gateway) &&
        gateway.Scheme == "https" && gateway.Host == "func-supplyguard-dev-def4.azurewebsites.net" &&
        gateway.AbsolutePath.TrimEnd('/') == "/api/workflows" &&
        config["Workflow:ApiBaseUrl"]?.TrimEnd('/') == "https://app-supplyguard-dev-def4.azurewebsites.net" &&
        !string.IsNullOrWhiteSpace(config["Workflow:FunctionAudience"]);
    private bool StandingApproved => config["ScenarioRunner:CostPolicy"] switch
    {
        "StandingF2Only" => true,
        null or "" or "DailyOperatorCheck" => false,
        _ => throw new InvalidOperationException("ScenarioRunner:CostPolicy is not supported.")
    };
    public bool ExecutionAuthorised => ScenarioLifecycle.ExecutionAuthorised(StandingApproved,
        config["ScenarioRunner:BillingVerifiedUntil"], DateTimeOffset.UtcNow);
    public object Configuration => new { available = config.GetValue<bool>("ScenarioRunner:Enabled") && Connected && ExecutionAuthorised, historyAvailable = Connected,
        notice = !Connected ? "Fabric scenario runner not connected. No scenario compute or local fallback is used."
            : !config.GetValue<bool>("ScenarioRunner:Enabled") ? "New scenario runs are disabled. Existing run history and cleanup remain available."
            : !ExecutionAuthorised ? "A current operator check of Spark on-demand billing and capacity overage Off is required before paid runs."
            : StandingApproved ? "Standing approval for this existing F2 only; billing switches are not automatically rechecked. Each run needs paid-compute consent. No automatic scaling. Already-active capacity is left running."
            : "Runs use paid Fabric compute. Baseline data and cases are not changed. Capacity is paused after owned work finishes.",
        costPolicy = StandingApproved ? "standingF2Only" : "dailyOperatorCheck",
        engineVersion = "1.0.0", maxDurationDays = 90, horizonDays = 182 };
    private string Notebook => Guid.Parse(config["ScenarioRunner:NotebookId"]!).ToString();

    public async Task<object> PreflightAsync(CancellationToken ct)
    {
        if (!Guid.TryParse(config["ScenarioRunner:NotebookId"], out var notebook) ||
            notebook == Guid.Parse("104326f7-54e8-4bd5-8e79-f8cc78375884"))
            throw new InvalidOperationException("Configure the dedicated scenario notebook before checking its managed identity.");
        var source = await baseline.LoadAsync(ct);
        if (source.Dataset is null) throw new InvalidOperationException("A verified Fabric baseline is required for hosted preflight.");
        var before = await ReadBytesAsync("latest.json", 65_536, ct);
        var capacity = await CapacityStateAsync(ct);
        using var definition = await FabricAsync(HttpMethod.Get, $"notebooks/{notebook}", null, ct);
        var item = await definition.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
        if (item.GetProperty("id").GetGuid() != notebook)
            throw new InvalidDataException("Fabric returned a different notebook.");
        var active = await HasActiveJobsAsync(null, ct);
        var probeName = $"simulations/preflight/{Guid.NewGuid():N}.txt";
        var probe = BinaryData.FromString("SupplyGuard scenario identity probe; no baseline or case write.");
        await Container.GetBlobClient(probeName).UploadAsync(probe,
            new BlobUploadOptions { Conditions = new BlobRequestConditions { IfNoneMatch = ETag.All } }, ct);
        var readback = await ReadBytesAsync(probeName, 1024, ct);
        if (!readback.AsSpan().SequenceEqual(probe.ToArray()))
            throw new InvalidDataException("Private scenario storage probe failed its readback.");
        var after = await ReadBytesAsync("latest.json", 65_536, ct);
        if (!before.AsSpan().SequenceEqual(after))
            throw new ScenarioConflictException("The operational baseline pointer changed during preflight.");
        return new { checkedAt = DateTimeOffset.UtcNow, capacityState = capacity, activeNotebookJobs = active,
            notebookId = notebook, notebookName = item.GetProperty("displayName").GetString(),
            privateStorageReadWrite = "verified", baselinePointerUnchanged = true,
            baselineReleaseId = source.Source.ReleaseId, baselineSha256 = source.Source.Sha256,
            baselinePointerSha256 = Convert.ToHexString(SHA256.HashData(before)).ToLowerInvariant(),
            paidComputeStarted = false, probeName };
    }

    public async Task<ScenarioRun> CreateAsync(ScenarioParameters parameters, string owner, CancellationToken ct)
    {
        if (!config.GetValue<bool>("ScenarioRunner:Enabled") || !Connected || !ExecutionAuthorised) throw new InvalidOperationException("Fabric scenario execution is not enabled, configured and cost-authorised.");
        var existing = await ReadAsync(parameters.RunId, ct);
        if (existing is not null)
        {
            if (existing.Owner != owner || existing.Parameters.Fingerprint() != parameters.Fingerprint())
                throw new ScenarioConflictException("This submission ID already belongs to different scenario inputs.");
            await DispatchAsync(existing, ct);
            return existing;
        }
        var source = await baseline.LoadAsync(ct);
        if (source.Dataset is null || source.Source.ReleaseId != parameters.BaselineReleaseId ||
            source.Source.Sha256 != parameters.BaselineSha256)
            throw new ScenarioConflictException("The baseline changed or is not a verified Fabric release. Refresh before starting.");
        if (parameters.Validate(source.Medicines.Select(m => m.Id).ToArray()) is { } error)
            throw new ArgumentException(error);
        var now = DateTimeOffset.UtcNow;
        var run = new ScenarioRun(parameters.RunId, owner, parameters, now, now, now.AddMinutes(60),
            source.Source.ObservedAt ?? throw new InvalidDataException("Baseline observation date missing."),
            WorkflowBackend: WorkflowBackendRouting.SelectNewBackend(config));
        try { await Container.GetBlobClient($"{Prefix}{run.Id}/state.json").UploadAsync(
            BinaryData.FromObjectAsJson(run, ScenarioRun.Json),
            new BlobUploadOptions { Conditions = new BlobRequestConditions { IfNoneMatch = ETag.All } }, ct); }
        catch (RequestFailedException ex) when (ex.Status is 409 or 412)
        {
            var other = await ReadAsync(parameters.RunId, ct) ?? throw new InvalidDataException("Concurrent scenario submission disappeared.");
            if (other.Owner != owner || other.Parameters.Fingerprint() != parameters.Fingerprint())
                throw new ScenarioConflictException("Submission ID collision with different inputs.");
            run = other;
        }
        await DispatchAsync(run, ct);
        return run;
    }

    public async Task<IReadOnlyList<ScenarioRun>> ListAsync(string owner, CancellationToken ct)
    {
        if (!Connected) throw new InvalidOperationException("Scenario history is unavailable until private Fabric run storage is connected.");
        var items = new List<ScenarioRun>();
        await foreach (var item in Container.GetBlobsAsync(BlobTraits.None, BlobStates.None, Prefix, ct))
        {
            if (!item.Name.EndsWith("/state.json", StringComparison.Ordinal)) continue;
            var run = await ReadObjectAsync<ScenarioRun>(item.Name, 65_536, ct);
            if (run.Owner == owner) items.Add(run);
            if (items.Count >= 1000) throw new InvalidOperationException("Scenario history needs pagination before more runs can be listed.");
        }
        return items.OrderByDescending(r => r.CreatedAt).ToArray();
    }

    public async Task<ScenarioRun?> ReadAsync(string id, CancellationToken ct)
    {
        ValidateId(id);
        if (!Connected) throw new InvalidOperationException("Fabric scenario runner is not connected.");
        try { return await ReadObjectAsync<ScenarioRun>($"{Prefix}{id}/state.json", 65_536, ct); }
        catch (RequestFailedException ex) when (ex.Status == 404) { return null; }
    }

    public async Task<ScenarioResult> ResultAsync(ScenarioRun run, CancellationToken ct)
    {
        if (run.Status != "completed" || run.ResultSha256 is null) throw new ScenarioConflictException("This run has no verified completed result.");
        var payload = await ReadBytesAsync($"{Prefix}{run.Id}/result.json", 8_388_608, ct);
        if (Convert.ToHexString(SHA256.HashData(payload)).ToLowerInvariant() != run.ResultSha256)
            throw new InvalidDataException("Stored scenario output changed after verification.");
        var result = JsonSerializer.Deserialize<ScenarioResult>(payload, ScenarioRun.Json)
            ?? throw new InvalidDataException("Scenario output is missing.");
        result.Validate(run);
        return result;
    }

    public async Task CancelRunAsync(ScenarioRun run, CancellationToken ct)
    {
        if (run.Terminal) throw new ScenarioConflictException("A finished scenario cannot be cancelled.");
        EnsureBackendWorkflow(run, allowUnmappedLegacy: WorkflowBackendRouting.AllowsUnmappedLegacy(config));
        var blob = Container.GetBlobClient($"{Prefix}{run.Id}/cancel");
        await blob.UploadAsync(BinaryData.FromString("cancel requested"), overwrite: true, cancellationToken: ct);
        await DispatchAsync(run, ct);
    }

    public async Task<string> AdvanceAsync(string id, string callerBackend, CancellationToken ct)
    {
        var run = await ReadAsync(id, ct) ?? throw new InvalidDataException("Scenario run is missing.");
        var allowUnmappedLegacy = WorkflowBackendRouting.AllowsUnmappedLegacy(config);
        EnsureBackendWorkflow(run, callerBackend, allowUnmappedLegacy);
        if (run.Terminal) return run.Status;
        var lockBlob = Container.GetBlobClient("simulations/capacity-owner.json");
        try { await lockBlob.UploadAsync(BinaryData.FromString("{}"),
            new BlobUploadOptions { Conditions = new BlobRequestConditions { IfNoneMatch = ETag.All } }, ct); }
        catch (RequestFailedException ex) when (ex.Status is 409 or 412) { /* Another request established the same lock. */ }
        var lease = lockBlob.GetBlobLeaseClient(Guid.NewGuid().ToString());
        try
        {
            await lease.AcquireAsync(TimeSpan.FromSeconds(60), cancellationToken: ct);
            var previous = await ReadObjectAsync<Dictionary<string, string>>("simulations/capacity-owner.json", 1024, ct);
            if (previous.TryGetValue("runId", out var previousId) && previousId != id)
            {
                var kind = previous.GetValueOrDefault("operationKind", "scenario");
                bool blocked;
                if (kind == "baseline-refresh")
                {
                    ValidateId(previousId);
                    var refresh = await ReadObjectAsync<RefreshOwnership>($"refreshes/runs/{previousId}/state.json", 8192, ct);
                    blocked = refresh.Status switch
                    {
                        "completed" or "failed" or "cancelled" or "skipped" => false,
                        "running" => true,
                        _ => throw new InvalidDataException("Unknown refresh-owner state; operator reconciliation is required.")
                    };
                }
                else if (kind == "scenario")
                {
                    var previousRun = await ReadAsync(previousId, ct)
                        ?? throw new InvalidDataException("Capacity owner has no run record. Operator reconciliation is required.");
                    blocked = !previousRun.Terminal;
                }
                else throw new InvalidDataException("Unknown capacity operation; operator reconciliation is required.");
                if (blocked)
                {
                    await lease.ReleaseAsync(cancellationToken: ct);
                    return "queued";
                }
            }
        }
        catch (RequestFailedException ex) when (ex.Status is 409 or 412) { return "queued"; }
        using var renew = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var renewal = RenewAsync(lease, renew);
        ct = renew.Token;
        try
        {
            var stateBlob = Container.GetBlobClient($"{Prefix}{id}/state.json");
            var state = await ReadRunVersionedAsync(stateBlob, ct);
            run = state.Run;
            if (run.Id != id) throw new InvalidDataException("Scenario state does not match the requested run.");
            EnsureBackendWorkflow(run, callerBackend, allowUnmappedLegacy);
            var stateVersion = state.Version;
            var backend = run.WorkflowBackend;
            async Task SaveRunAsync(ScenarioRun value)
            {
                stateVersion = await SaveRunVersionedAsync(stateBlob, value, id, backend, stateVersion, ct,
                    allowUnmappedLegacy);
            }
            await lockBlob.UploadAsync(BinaryData.FromObjectAsJson(new { runId = id }),
                new BlobUploadOptions { Conditions = new BlobRequestConditions { LeaseId = lease.LeaseId } }, ct);
            var cancel = await Container.GetBlobClient($"{Prefix}{id}/cancel").ExistsAsync(ct);
            run = run with { CancelRequested = run.CancelRequested || cancel.Value ||
                (run.JobId is null && (!ExecutionAuthorised || !config.GetValue<bool>("ScenarioRunner:Enabled"))) };
            try { run = await ScenarioLifecycle.AdvanceAsync(run, this, SaveRunAsync, DateTimeOffset.UtcNow, ct,
                allowActiveCapacity: StandingApproved); }
            catch (Exception ex) when (ex is not (OperationCanceledException or ScenarioConflictException))
            {
                logger.LogError(ex, "Scenario advance failed for {RunId}", id);
                var persisted = await ReadAsync(id, ct) ?? run;
                var uncertain = persisted.Status == "submitting" &&
                    ex is not HttpRequestException { StatusCode: not null } && ex is not RequestFailedException;
                run = persisted with { Error = uncertain
                    ? "Submission outcome unknown. Operator reconciliation is required; capacity may remain billable."
                    : "Fabric scenario step failed. Cleanup will retry; inspect the run's server logs.",
                    Status = uncertain ? "cleanupRequired"
                        : persisted.JobId is not null && persisted.Status is "running" or "cancelling" ? "running" : "finalizing",
                    CancelRequested = true,
                    Outcome = persisted.Status == "finalizing" && persisted.ResultSha256 is not null ? persisted.Outcome : "failed",
                    UpdatedAt = DateTimeOffset.UtcNow };
                await SaveRunAsync(run);
            }
            if (run.Terminal)
            {
                await lockBlob.UploadAsync(BinaryData.FromString("{}"), new BlobUploadOptions {
                    Conditions = new BlobRequestConditions { LeaseId = lease.LeaseId } }, ct);
            }
            return run.Status;
        }
        finally
        {
            renew.Cancel();
            try { await renewal; } catch (OperationCanceledException) when (renew.IsCancellationRequested) { }
            using var releaseTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            await lease.ReleaseAsync(cancellationToken: releaseTimeout.Token);
        }
    }

    private static async Task RenewAsync(BlobLeaseClient lease, CancellationTokenSource operation)
    {
        try
        {
            while (true)
            {
                await Task.Delay(TimeSpan.FromSeconds(20), operation.Token);
                await lease.RenewAsync(cancellationToken: operation.Token);
            }
        }
        catch (OperationCanceledException) when (operation.IsCancellationRequested) { throw; }
        catch { operation.Cancel(); throw; }
    }
    internal static async Task<(ScenarioRun Run, ETag Version)> ReadRunVersionedAsync(BlobClient blob, CancellationToken ct)
    {
        var (bytes, version) = await ReadBlobAsync(blob, 65_536, ct);
        var run = JsonSerializer.Deserialize<ScenarioRun>(bytes, ScenarioRun.Json)
            ?? throw new InvalidDataException("Scenario object is missing.");
        return (run, version);
    }

    internal static async Task<ETag> SaveRunVersionedAsync(BlobClient blob, ScenarioRun run,
        string expectedId, string? expectedBackend, ETag version, CancellationToken ct, bool allowUnmappedLegacy = true)
    {
        if (run.Id != expectedId || run.WorkflowBackend != expectedBackend)
            throw new ScenarioConflictException("Scenario identity or workflow ownership changed during the operation.");
        EnsureBackendWorkflow(run, allowUnmappedLegacy: allowUnmappedLegacy);
        try
        {
            var result = await blob.UploadAsync(BinaryData.FromObjectAsJson(run, ScenarioRun.Json),
                new BlobUploadOptions { Conditions = new BlobRequestConditions { IfMatch = version } }, ct);
            return result.Value.ETag;
        }
        catch (RequestFailedException ex) when (ex.Status == 412)
        {
            throw new ScenarioConflictException("Scenario state changed concurrently; retry using the stored state.");
        }
    }
    private sealed record RefreshOwnership(string Status);
    public async Task RecoverDispatchAsync(CancellationToken ct)
    {
        if (!Connected) return;
        await foreach (var blob in Container.GetBlobsAsync(BlobTraits.None, BlobStates.None, Prefix, ct))
        {
            if (!blob.Name.EndsWith("/state.json", StringComparison.Ordinal)) continue;
            var run = await ReadObjectAsync<ScenarioRun>(blob.Name, 65_536, ct);
            if (!run.Terminal && run.Status != "cleanupRequired") await DispatchAsync(run, ct);
        }
    }
    private async Task DispatchAsync(ScenarioRun run, CancellationToken ct)
    {
        EnsureBackendWorkflow(run, allowUnmappedLegacy: WorkflowBackendRouting.AllowsUnmappedLegacy(config));
        var (url, audience) = WorkflowBackendRouting.GetEndpoint(config,
            run.WorkflowBackend ?? WorkflowBackendRouting.Legacy);
        using var response = await SendAsync(HttpMethod.Post, $"{url}/scenario-start",
            audience.TrimEnd('/') + "/.default",
            new { caseId = run.Id, instanceId = $"scenario-{run.Id}", apiBaseUrl = config["Workflow:ApiBaseUrl"] }, ct);
        response.EnsureSuccessStatusCode();
    }
    internal static void EnsureBackendWorkflow(ScenarioRun run, string? expectedBackend = null,
        bool allowUnmappedLegacy = true)
    {
        var backend = run.WorkflowBackend ?? WorkflowBackendRouting.Legacy;
        if (backend is not (WorkflowBackendRouting.Legacy or WorkflowBackendRouting.Scheduler) ||
            (run.WorkflowBackend is null && !allowUnmappedLegacy) ||
            (expectedBackend is not null && backend != expectedBackend))
            throw new InvalidOperationException("Scenario workflow is not owned by the calling backend.");
    }
    public async Task<string> CapacityStateAsync(CancellationToken ct)
    {
        using var response = await ArmAsync(HttpMethod.Get, "", ct);
        using var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
        if (doc.RootElement.GetProperty("sku").GetProperty("name").GetString() != "F2" ||
            doc.RootElement.GetProperty("tags").GetProperty("application").GetString() != "SupplyGuard")
            throw new InvalidDataException("Scenario capacity is outside the approved F2 scope.");
        return doc.RootElement.GetProperty("properties").GetProperty("state").GetString() ?? "";
    }
    public async Task ResumeAsync(CancellationToken ct) { using var response = await ArmAsync(HttpMethod.Post, "/resume", ct); }
    public async Task PauseAsync(CancellationToken ct) { using var response = await ArmAsync(HttpMethod.Post, "/suspend", ct); }
    public async Task<bool> HasActiveJobsAsync(string? exceptJob, CancellationToken ct)
    {
        foreach (var notebook in await ReadFabricPagesAsync("notebooks", ct))
        {
            var notebookId = notebook.GetProperty("id").GetGuid();
            var entries = await ReadFabricPagesAsync($"items/{notebookId}/jobs/instances", ct);
            foreach (var job in entries)
            {
                var status = job.GetProperty("status").GetString();
                if (status is not ("NotStarted" or "InProgress" or "Completed" or "Failed" or "Cancelled" or "Canceled" or "Deduped"))
                    throw new InvalidDataException("Unknown Fabric job state; idleness is not proven.");
                if (job.GetProperty("id").GetString() != exceptJob && status is "NotStarted" or "InProgress") return true;
            }
        }
        return false;
    }
    private async Task<IReadOnlyList<JsonElement>> ReadFabricPagesAsync(string path, CancellationToken ct)
    {
        var values = new List<JsonElement>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        string? token = null;
        for (var page = 0; page < 100; page++)
        {
            var target = token is null ? path : $"{path}?continuationToken={Uri.EscapeDataString(token)}";
            using var response = await FabricAsync(HttpMethod.Get, target, null, ct);
            var body = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
            foreach (var value in body.GetProperty("value").EnumerateArray()) values.Add(value.Clone());
            if (body.TryGetProperty("continuationToken", out var next) && next.ValueKind is not JsonValueKind.Null)
            {
                if (next.ValueKind != JsonValueKind.String) throw new InvalidDataException("Fabric returned an invalid pagination token.");
                token = next.GetString();
            }
            else token = null;
            if (string.IsNullOrEmpty(token)) return values;
            if (!seen.Add(token)) throw new InvalidDataException("Fabric pagination repeated a token; idleness is not proven.");
        }
        throw new InvalidDataException("Fabric pagination exceeded its bounded scan; idleness is not proven.");
    }
    public async Task<ScenarioSubmission> SubmitAsync(ScenarioRun run, CancellationToken ct)
    {
        var requestBlob = Container.GetBlobClient($"{Prefix}{run.Id}/request.json");
        await requestBlob.UploadAsync(BinaryData.FromObjectAsJson(run.Parameters, ScenarioRun.Json),
            new BlobUploadOptions { Conditions = new BlobRequestConditions { IfNoneMatch = ETag.All } }, ct);
        using var response = await FabricAsync(HttpMethod.Post, $"notebooks/{Notebook}/jobs/execute/instances?beta=false",
            new { parameters = new[] { new { name = "run_id", value = run.Id, type = "Text" } } }, ct);
        var location = response.Headers.Location ?? throw new InvalidDataException("Fabric omitted the submitted job location.");
        if (!Guid.TryParse(location.Segments.Last().TrimEnd('/'), out var job)) throw new InvalidDataException("Invalid Fabric job ID.");
        return new ScenarioSubmission(job.ToString(),
            (int)Math.Ceiling(response.Headers.RetryAfter?.Delta?.TotalSeconds ??
                (response.Headers.RetryAfter?.Date - DateTimeOffset.UtcNow)?.TotalSeconds ?? 60));
    }
    public async Task<string> JobStateAsync(string jobId, CancellationToken ct)
    {
        using var response = await FabricAsync(HttpMethod.Get, $"items/{Notebook}/jobs/instances/{Guid.Parse(jobId)}", null, ct);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
        return body.GetProperty("status").GetString() ?? "";
    }
    public async Task CancelAsync(string jobId, CancellationToken ct)
    { using var response = await FabricAsync(HttpMethod.Post, $"items/{Notebook}/jobs/instances/{Guid.Parse(jobId)}/cancel", null, ct); }
    public async Task<string> VerifyResultAsync(ScenarioRun run, CancellationToken ct)
    {
        var payload = await ReadBytesAsync($"{Prefix}{run.Id}/result.json", 8_388_608, ct);
        var result = JsonSerializer.Deserialize<ScenarioResult>(payload, ScenarioRun.Json)
            ?? throw new InvalidDataException("Fabric result is missing.");
        result.Validate(run);
        return Convert.ToHexString(SHA256.HashData(payload)).ToLowerInvariant();
    }
    private async Task<T> ReadObjectAsync<T>(string name, int maximumBytes, CancellationToken ct) =>
        JsonSerializer.Deserialize<T>(await ReadBytesAsync(name, maximumBytes, ct), ScenarioRun.Json)
        ?? throw new InvalidDataException("Scenario object is missing.");
    private async Task<byte[]> ReadBytesAsync(string name, int maximumBytes, CancellationToken ct) =>
        (await ReadBlobAsync(Container.GetBlobClient(name), maximumBytes, ct)).Bytes;
    private static async Task<(byte[] Bytes, ETag Version)> ReadBlobAsync(BlobClient blob, int maximumBytes, CancellationToken ct)
    {
        using var output = new MemoryStream();
        var response = await blob.DownloadStreamingAsync(
            new BlobDownloadOptions { Range = new HttpRange(0, maximumBytes + 1L) }, ct);
        await using var stream = response.Value.Content;
        var buffer = new byte[8192];
        int count;
        while ((count = await stream.ReadAsync(buffer, ct)) != 0)
        {
            if (output.Length + count > maximumBytes) throw new InvalidDataException("Scenario object exceeds its size limit.");
            output.Write(buffer, 0, count);
        }
        return (output.ToArray(), response.Value.Details.ETag);
    }
    private Task<HttpResponseMessage> ArmAsync(HttpMethod method, string action, CancellationToken ct) =>
        SendAsync(method, $"https://management.azure.com{Capacity}{action}?api-version=2023-11-01",
            "https://management.azure.com/.default", null, ct);
    private Task<HttpResponseMessage> FabricAsync(HttpMethod method, string path, object? body, CancellationToken ct) =>
        SendAsync(method, $"https://api.fabric.microsoft.com/v1/workspaces/{Workspace}/{path}",
            "https://api.fabric.microsoft.com/.default", body, ct);
    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, string scope, object? body, CancellationToken ct)
    {
        var token = await credential.GetTokenAsync(new TokenRequestContext([scope]), ct);
        using var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
        if (body is not null) request.Content = JsonContent.Create(body);
        var response = await clients.CreateClient().SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            var status = response.StatusCode;
            string? code = null;
            if (response.Content.Headers.ContentType?.MediaType == "application/json")
            {
                using var details = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
                if (details.RootElement.TryGetProperty("errorCode", out var fabricCode))
                    code = fabricCode.GetString();
                else if (details.RootElement.TryGetProperty("error", out var armError) &&
                    armError.TryGetProperty("code", out var armCode))
                    code = armCode.GetString();
            }
            response.Dispose();
            throw new HttpRequestException($"Scenario service returned HTTP {(int)status}, code {code ?? "not provided"}.", null, status);
        }
        return response;
    }
    public static void ValidateId(string id)
    {
        if (!System.Text.RegularExpressions.Regex.IsMatch(id, "^[a-f0-9]{32}$"))
            throw new ArgumentException("Invalid scenario run ID.");
    }
}

public sealed class ScenarioConflictException(string message) : Exception(message);

public sealed class ScenarioDispatcher(ScenarioRunner runner, ILogger<ScenarioDispatcher> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await runner.RecoverDispatchAsync(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogError(ex, "Scenario workflow dispatch recovery failed; stored runs remain pending."); }
            try { await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
        }
    }
}
