using System.Security.Cryptography;
using Azure;
using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using SupplyGuard.Core;

namespace SupplyGuard.Api.Infrastructure;

public sealed record OperationalSnapshot(IReadOnlyList<MedicineAvailabilityInfo> Medicines,
    IReadOnlyList<ScenarioInfo> Scenarios, DataSourceInfo Source, FabricScenarioData? Dataset = null)
{
    public bool MatchesRelease(string? expected) => Dataset is null || expected == Source.ReleaseId;

    public SourceRelease CreateSource(string scenario, string medicineId, DateTimeOffset now) =>
        Dataset is not null ? Dataset.CreateSource(medicineId, now)
            : SyntheticSourceGenerator.Create(scenario, now, medicineId);
}

public interface IOperationalDataSource
{
    Task<OperationalSnapshot> LoadAsync(CancellationToken ct);
}

public sealed class ApplicationScenarioDataSource : IOperationalDataSource
{
    public Task<OperationalSnapshot> LoadAsync(CancellationToken ct) => Task.FromResult(new OperationalSnapshot(
        MedicineCatalog.Snapshot(), ScenarioCatalog.All,
        new DataSourceInfo("Application", "application-scenario", "Generated application snapshots",
            null, null, null, null, "scenario",
            "Generated scenarios, not connected business feeds or clinical guidance.")));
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

    public async Task<OperationalSnapshot> LoadAsync(CancellationToken ct)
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
                _cached = FabricScenarioData.Parse(manifest, payload, DateTimeOffset.UtcNow);
                _pointerHash = pointerHash;
            }
            _cached.EnsureCurrent(DateTimeOffset.UtcNow);
            return new OperationalSnapshot(_cached.Release.Medicines.Select(x =>
                new MedicineAvailabilityInfo(x.Id, x.Product, x.Stock, x.Outlook)).ToArray(),
                [FabricScenarioData.Scenario], _cached.Source, _cached);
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
