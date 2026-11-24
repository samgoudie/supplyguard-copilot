using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Azure.Core;
using Azure.Identity;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.DurableTask;
using Microsoft.DurableTask.Client;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SupplyGuard.Core;

namespace SupplyGuard.Functions;

public sealed class SupplyGuardWorkflow(
    IConfiguration configuration, IHttpClientFactory clients, IAgentService agent, ILogger<SupplyGuardWorkflow> logger)
{
    [Function("WorkflowGateway")]
    public async Task<HttpResponseData> Gateway(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "workflows/{action}")] HttpRequestData request,
        string action,
        [DurableClient] DurableTaskClient durableClient,
        CancellationToken ct)
    {
        var rejectionReason = ApiCallerRejectionReason(request, configuration);
        if (rejectionReason is not null)
        {
            logger.LogWarning(
                "Rejected workflow gateway request action={Action} reason={Reason}",
                action, rejectionReason);
            return request.CreateResponse(HttpStatusCode.Forbidden);
        }
        var payload = await JsonSerializer.DeserializeAsync<WorkflowRequest>(request.Body,
            new JsonSerializerOptions(JsonSerializerDefaults.Web), ct);
        if (payload is null || string.IsNullOrWhiteSpace(payload.CaseId)) return request.CreateResponse(HttpStatusCode.BadRequest);
        if (action == "scenario-start")
        {
            if (!Guid.TryParseExact(payload.CaseId, "N", out _) ||
                payload.InstanceId != $"scenario-{payload.CaseId}" ||
                payload.ApiBaseUrl != configuration["Workflow:ApiBaseUrl"])
                return request.CreateResponse(HttpStatusCode.BadRequest);
            var scenario = await durableClient.GetInstanceAsync(payload.InstanceId, false, ct);
            if (scenario is null || scenario.RuntimeStatus is OrchestrationRuntimeStatus.Failed or OrchestrationRuntimeStatus.Terminated)
                await durableClient.ScheduleNewOrchestrationInstanceAsync("ScenarioPlanningOrchestrator",
                    payload.CaseId, new StartOrchestrationOptions { InstanceId = payload.InstanceId }, ct);
        }
        else if (action == "start")
        {
            if (string.IsNullOrWhiteSpace(payload.InstanceId)) return request.CreateResponse(HttpStatusCode.BadRequest);
            var existing = await durableClient.GetInstanceAsync(payload.InstanceId, false, ct);
            if (existing is null)
            {
                await durableClient.ScheduleNewOrchestrationInstanceAsync("SupplyGuardOrchestratorV2",
                    new WorkflowInput(payload.CaseId, payload.ApiBaseUrl ?? "", payload.Version),
                    new StartOrchestrationOptions { InstanceId = payload.InstanceId }, ct);
                logger.LogInformation("Scheduled Durable investigation instance.");
            }
            else
                logger.LogInformation("Durable investigation instance already exists with status={Status}.", existing.RuntimeStatus);
        }
        else if (action == "signal" && (payload.Event is "approve" or "reject") &&
                 !string.IsNullOrWhiteSpace(payload.InstanceId))
        {
            var existing = await durableClient.GetInstanceAsync(payload.InstanceId, false, ct);
            if (existing is null) return request.CreateResponse(HttpStatusCode.NotFound);
            if (existing.RuntimeStatus is OrchestrationRuntimeStatus.Running or OrchestrationRuntimeStatus.Pending or OrchestrationRuntimeStatus.Suspended)
                await durableClient.RaiseEventAsync(payload.InstanceId, "Decision", payload.Event, ct);
            else
                logger.LogInformation("Decision recorded after the Durable investigation ended with status={Status}.", existing.RuntimeStatus);
        }
        else return request.CreateResponse(HttpStatusCode.BadRequest);
        var response = request.CreateResponse(HttpStatusCode.Accepted);
        await response.WriteAsJsonAsync(new { id = payload.CaseId, status = "accepted" }, ct);
        return response;
    }

    // Keep the original orchestration unchanged so already-running histories replay safely.
    [Function("SupplyGuardOrchestrator")]
    public static async Task<string> Orchestrate([OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var input = context.GetInput<WorkflowInput>() ?? throw new InvalidOperationException("Missing workflow input.");
        var status = await context.CallActivityAsync<string>("BeginAnalysis", input);
        if (status == "escalated") return "escalated";
        var decision = context.WaitForExternalEvent<string>("Decision");
        using var timerCancellation = new CancellationTokenSource();
        var expiry = context.CreateTimer(context.CurrentUtcDateTime.AddHours(4), timerCancellation.Token);
        var completed = await Task.WhenAny(decision, expiry);
        if (completed == decision)
        {
            timerCancellation.Cancel();
            return await decision;
        }
        await context.CallActivityAsync("RecordExpiry", input);
        return "expired";
    }

    [Function("SupplyGuardOrchestratorV2")]
    public static async Task<string> OrchestrateV2([OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var input = context.GetInput<WorkflowInput>() ?? throw new InvalidOperationException("Missing workflow input.");
        return await context.CallActivityAsync<string>("BeginAnalysis", input);
    }

    [Function("BeginAnalysis")]
    public async Task<string> BeginAnalysis([ActivityTrigger] WorkflowInput input, CancellationToken ct)
    {
        try
        {
            var source = await GetSourceAsync(input, ct);
            var (output, metrics) = await agent.RunAsync(source, ct);
            return await PostApiAsync(input, "complete", new WorkflowCompletion(input.Version, source.Hash, output, metrics), ct)
                ?? throw new InvalidDataException("API workflow completion returned no case status.");
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception failure)
        {
            try { await PostApiAsync(input, "fail", new { version = input.Version }, ct); }
            catch (Exception reportingFailure)
            {
                throw new AggregateException("Investigation and failure reporting both failed.", failure, reportingFailure);
            }
            throw;
        }
    }

    [Function("RecordExpiry")]
    public async Task RecordExpiry([ActivityTrigger] WorkflowInput input, CancellationToken ct)
    {
        await PostApiAsync(input, "expire", new { version = input.Version }, ct);
    }

    private async Task<SourceRelease> GetSourceAsync(WorkflowInput input, CancellationToken ct)
    {
        var audience = configuration["Workflow:ApiAudience"]
            ?? throw new InvalidOperationException("Workflow:ApiAudience is required.");
        var token = await new DefaultAzureCredential().GetTokenAsync(
            new TokenRequestContext([$"{audience.TrimEnd('/')}/.default"]), ct);
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{input.ApiBaseUrl.TrimEnd('/')}/internal/workflows/{input.CaseId}/start");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
        request.Content = JsonContent.Create(new { version = input.Version });
        using var response = await clients.CreateClient().SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"SupplyGuard API source request returned {(int)response.StatusCode}.");
        return await response.Content.ReadFromJsonAsync<SourceRelease>(cancellationToken: ct)
            ?? throw new InvalidDataException("SupplyGuard API returned no source release.");
    }

    private async Task<string?> PostApiAsync(WorkflowInput input, string action, object payload, CancellationToken ct)
    {
        var audience = configuration["Workflow:ApiAudience"]
            ?? throw new InvalidOperationException("Workflow:ApiAudience is required.");
        var token = await new DefaultAzureCredential().GetTokenAsync(
            new TokenRequestContext([$"{audience.TrimEnd('/')}/.default"]), ct);
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{input.ApiBaseUrl.TrimEnd('/')}/internal/workflows/{input.CaseId}/{action}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
        request.Content = JsonContent.Create(payload);
        using var response = await clients.CreateClient().SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"SupplyGuard API workflow callback returned {(int)response.StatusCode}.");
        if (action != "complete") return null;
        using var result = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
        return result.RootElement.GetProperty("status").GetString();
    }

    private static string? ApiCallerRejectionReason(HttpRequestData request, IConfiguration config)
    {
        if (!string.Equals(Environment.GetEnvironmentVariable("WEBSITE_AUTH_ENABLED"), "true", StringComparison.OrdinalIgnoreCase))
            return "platformAuthenticationDisabled";
        var encoded = request.Headers.TryGetValues("X-MS-CLIENT-PRINCIPAL", out var values) ? values.FirstOrDefault() : null;
        if (encoded is null) return "platformPrincipalMissing";
        try
        {
            using var document = JsonDocument.Parse(Convert.FromBase64String(encoded));
            var claims = document.RootElement.GetProperty("claims").EnumerateArray()
                .ToDictionary(c => c.GetProperty("typ").GetString() ?? "", c => c.GetProperty("val").GetString() ?? "", StringComparer.OrdinalIgnoreCase);
            if (!claims.TryGetValue("http://schemas.microsoft.com/identity/claims/objectidentifier", out var oid) ||
                !string.Equals(oid, config["Workflow:ApiIdentityObjectId"], StringComparison.OrdinalIgnoreCase))
                return "apiIdentityMismatch";
            if (!claims.TryGetValue("http://schemas.microsoft.com/identity/claims/tenantid", out var tid) ||
                !string.Equals(tid, config["Authentication:TenantId"], StringComparison.OrdinalIgnoreCase))
                return "tenantMismatch";
            return null;
        }
        catch (Exception ex) when (ex is FormatException or JsonException or KeyNotFoundException or InvalidOperationException)
        {
            return "platformPrincipalInvalid";
        }
    }

    private sealed record WorkflowRequest(string CaseId, string? InstanceId, int Version, string? Event, string? ApiBaseUrl);
    public sealed record WorkflowInput(string CaseId, string ApiBaseUrl, int Version);
}
