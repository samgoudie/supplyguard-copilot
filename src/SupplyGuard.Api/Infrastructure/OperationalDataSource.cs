using System.Security.Cryptography;
using Azure;
using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using SupplyGuard.Core;

namespace SupplyGuard.Api.Infrastructure;

public sealed record OperationalSnapshot(IReadOnlyList<MedicineAvailabilityInfo> Medicines,
    IReadOnlyList<ScenarioInfo> Scenarios, DataSourceInfo Source, FabricScenarioData? Dataset = null, bool ReadOnly = false)
{
    public bool MatchesRelease(string? expected) => !ReadOnly && (Dataset is null || expected == Source.ReleaseId);

    public SourceRelease CreateSource(string scenario, string medicineId, DateTimeOffset now)
    {
        if (ReadOnly) throw new InvalidOperationException("Historical snapshots cannot create actionable case evidence.");
        return Dataset is not null
            ? scenario == FabricScenarioData.PriceShockScenarioId
                ? Dataset.CreatePriceShockSource(medicineId, now)
                : Dataset.CreateSource(medicineId, now)
            : SyntheticSourceGenerator.Create(scenario, now, medicineId);
    }

    public static OperationalSnapshot FromDataset(FabricScenarioData data, bool historical, DateTimeOffset now)
    {
        if (!historical) data.EnsureCurrent(now);
        return new(data.Release.Medicines.Select(x => new MedicineAvailabilityInfo(
                x.Id, x.Product, x.Stock, x.Outlook, x.Planning)).ToArray(),
            [FabricScenarioData.Scenario, FabricScenarioData.PriceShockScenario],
            historical ? data.HistoricalSource(now) : data.Source, data, historical);
    }
}

public interface IOperationalDataSource
{
    Task<OperationalSnapshot> LoadAsync(CancellationToken ct);
    Task<OperationalSnapshot> LoadHistoricalAsync(CancellationToken ct);
}

public sealed class ApplicationScenarioDataSource : IOperationalDataSource
{
    public Task<OperationalSnapshot> LoadAsync(CancellationToken ct) => Task.FromResult(new OperationalSnapshot(
        MedicineCatalog.Snapshot(), ScenarioCatalog.All,
        new DataSourceInfo("Application", "application-scenario", "Generated application snapshots",
            null, null, null, null, "scenario",
            "Generated scenarios, not connected business feeds or clinical guidance.")));

    public async Task<OperationalSnapshot> LoadHistoricalAsync(CancellationToken ct)
    {
        var snapshot = await LoadAsync(ct);
        return snapshot with { ReadOnly = true, Source = snapshot.Source with
        {
            Health = "historical", Detail = "Explicit read-only local snapshot, not current operational availability."
        } };
    }
}

public sealed class FabricOperationalDataSource : IOperationalDataSource
{
    private readonly BlobContainerClient _container;
    private readonly string _workspaceId;
    private readonly string _lakehouseId;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private FabricScenarioData? _cached;
    private string? _pointerHash;

    public FabricOperationalDataSource(IConfiguration configuration)
    {
        var lake = new Uri(configuration["Lake:ServiceUri"]
            ?? throw new InvalidOperationException("Lake:ServiceUri is required for Fabric serving."));
        if (lake.Scheme != Uri.UriSchemeHttps || !lake.Host.EndsWith(".dfs.core.windows.net", StringComparison.OrdinalIgnoreCase) ||
            lake.AbsolutePath != "/" || !string.IsNullOrEmpty(lake.Query) || !string.IsNullOrEmpty(lake.UserInfo))
            throw new InvalidOperationException("Fabric serving requires the existing HTTPS lake service endpoint.");
        _workspaceId = RequiredGuid(configuration, "Fabric:WorkspaceId");
        _lakehouseId = RequiredGuid(configuration, "Fabric:LakehouseId");
        var endpoint = new UriBuilder(lake) { Host = lake.Host.Replace(".dfs.", ".blob.", StringComparison.OrdinalIgnoreCase) }.Uri;
        var options = new BlobClientOptions();
        options.Retry.MaxRetries = 2;
        options.Retry.NetworkTimeout = TimeSpan.FromSeconds(30);
        _container = new BlobServiceClient(endpoint, new DefaultAzureCredential(), options)
            .GetBlobContainerClient("fabric-serving");
    }

    public Task<OperationalSnapshot> LoadAsync(CancellationToken ct) => LoadVerifiedAsync(false, ct);
    public Task<OperationalSnapshot> LoadHistoricalAsync(CancellationToken ct) => LoadVerifiedAsync(true, ct);

    private async Task<OperationalSnapshot> LoadVerifiedAsync(bool historical, CancellationToken ct)
    {
        await _gate.WaitAsync(ct);
        try
        {
            var pointer = await ReadBoundedAsync("latest.json", 65_536, ct);
            var pointerHash = Convert.ToHexString(SHA256.HashData(pointer));
            if (_cached is null || pointerHash != _pointerHash)
            {
                var manifest = FabricScenarioData.ParseManifest(pointer);
                if (manifest.WorkspaceId != _workspaceId || manifest.LakehouseId != _lakehouseId)
                    throw new InvalidDataException("Fabric release belongs to a different workspace or Lakehouse.");
                var payload = await ReadBoundedAsync(manifest.BlobName, manifest.ServingBytes, ct);
                _cached = FabricScenarioData.ParseHistorical(manifest, payload, DateTimeOffset.UtcNow);
                _pointerHash = pointerHash;
            }
            return OperationalSnapshot.FromDataset(_cached, historical, DateTimeOffset.UtcNow);
        }

        finally { _gate.Release(); }
    }

    private async Task<byte[]> ReadBoundedAsync(string name, int limit, CancellationToken ct)
    {
        var result = await _container.GetBlobClient(name).DownloadStreamingAsync(
            new BlobDownloadOptions { Range = new HttpRange(0, limit + 1L) }, ct);
        await using var stream = result.Value.Content;
        using var content = new MemoryStream();
        var buffer = new byte[8192];
        int count;
        while ((count = await stream.ReadAsync(buffer, ct)) != 0)
        {
            if (content.Length + count > limit)
                throw new InvalidDataException($"Fabric serving object {name} exceeds its permitted length.");
            content.Write(buffer, 0, count);
        }
        return content.ToArray();
    }

    private static string RequiredGuid(IConfiguration configuration, string key) =>
        Guid.TryParse(configuration[key], out var value) ? value.ToString()
            : throw new InvalidOperationException($"{key} must identify the approved Fabric resource.");
}

public sealed class ReplayFabricDataSource(IConfiguration configuration) : IOperationalDataSource
{
    public Task<OperationalSnapshot> LoadAsync(CancellationToken ct) => LoadVerifiedAsync(false, ct);
    public Task<OperationalSnapshot> LoadHistoricalAsync(CancellationToken ct) => LoadVerifiedAsync(true, ct);

    private async Task<OperationalSnapshot> LoadVerifiedAsync(bool historical, CancellationToken ct)
    {
        var folder = configuration["Replay:FabricFixturePath"]
            ?? throw new InvalidOperationException("An explicit local verified-fixture directory is required.");
        var pointer = await ReadAsync(Path.Combine(folder, "latest.json"), 65_536, ct);
        var manifest = FabricScenarioData.ParseManifest(pointer);
        var payload = await ReadAsync(Path.Combine(folder, manifest.BlobName), manifest.ServingBytes, ct);
        var data = FabricScenarioData.ParseHistorical(manifest, payload, DateTimeOffset.UtcNow);
        var snapshot = OperationalSnapshot.FromDataset(data, historical, DateTimeOffset.UtcNow);
        return snapshot with { Source = snapshot.Source with
        {
            Provider = "LocalFixture", Label = "Verified local synthetic fixture",
            Detail = "Local-only generated fixture, not a Fabric execution or live stock feed. " + snapshot.Source.Detail
        } };
    }

    private static async Task<byte[]> ReadAsync(string path, int limit, CancellationToken ct)
    {
        if (new FileInfo(path).Length > limit) throw new InvalidDataException("Local fixture exceeds its bounded length.");
        var bytes = await File.ReadAllBytesAsync(path, ct);
        if (bytes.Length > limit) throw new InvalidDataException("Local fixture changed beyond its bounded length.");
        return bytes;
    }
}
