using System.Security.Cryptography;
using System.Text.Json;
using Azure.Identity;
using Azure.Storage.Blobs;
using SupplyGuard.Core;

namespace SupplyGuard.Api.Infrastructure;

public interface IEvidenceStore
{
    Task InitializeAsync(CancellationToken ct);
    Task StoreReleaseAsync(SourceRelease release, CancellationToken ct);
    Task<SourceRelease?> LoadReleaseAsync(string scenario, string evidenceId, CancellationToken ct);
    Task<bool> IsReadyAsync(CancellationToken ct);
}

public sealed class ReplayEvidenceStore(IConfiguration configuration, IWebHostEnvironment environment) : IEvidenceStore
{
    private readonly string _root = Path.GetFullPath(configuration["Replay:EvidencePath"] ??
        Path.Combine(environment.ContentRootPath, "App_Data", "evidence"));
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    public async Task StoreReleaseAsync(SourceRelease release, CancellationToken ct)
    {
        var path = GetPath(release.Scenario, $"release-{release.ReleaseId}");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporary = path + ".next";
        await using (var stream = File.Create(temporary))
            await JsonSerializer.SerializeAsync(stream, release, Json, ct);
        File.Move(temporary, path, true);
    }
    public async Task<SourceRelease?> LoadReleaseAsync(string scenario, string evidenceId, CancellationToken ct)
    {
        var path = GetPath(scenario, evidenceId);
        if (!File.Exists(path)) return null;
        await using var stream = File.OpenRead(path);
        var release = await JsonSerializer.DeserializeAsync<SourceRelease>(stream, Json, ct);
        if (release is not null && !SyntheticSourceGenerator.Verify(release))
            throw new InvalidDataException("Stored replay source failed its evidence fingerprint check.");
        return release;
    }
    public Task<bool> IsReadyAsync(CancellationToken ct) => Task.FromResult(true);
    public Task InitializeAsync(CancellationToken ct) => Task.CompletedTask;
    private string GetPath(string scenario, string evidenceId)
    {
        if (!ScenarioCatalog.IsValid(scenario) ||
            evidenceId.Length is < 9 or > 128 ||
            evidenceId.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-'))
            throw new InvalidDataException("Invalid synthetic evidence reference.");
        var path = Path.GetFullPath(Path.Combine(_root, scenario, evidenceId + ".json"));
        if (!path.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Evidence reference escaped its configured data directory.");
        return path;
    }
}

public sealed class AzureBlobEvidenceStore(IConfiguration configuration) : IEvidenceStore
{
    private readonly Uri _serviceUri = new(configuration["Blob:ServiceUri"]
        ?? throw new InvalidOperationException("Blob:ServiceUri is required in Azure."));
    private readonly string _container = configuration["Blob:Container"] ?? "supplyguard-evidence";
    private readonly DefaultAzureCredential _credential = new();

    private Task<BlobContainerClient> ContainerAsync(CancellationToken ct)
    {
        var container = new BlobServiceClient(_serviceUri, _credential).GetBlobContainerClient(_container);
        return Task.FromResult(container);
    }
    public async Task InitializeAsync(CancellationToken ct)
    {
        var container = new BlobServiceClient(_serviceUri, _credential).GetBlobContainerClient(_container);
        await container.CreateIfNotExistsAsync(cancellationToken: ct);
    }
    public async Task StoreReleaseAsync(SourceRelease release, CancellationToken ct)
    {
        if (!SyntheticSourceGenerator.Verify(release)) throw new InvalidDataException("Refusing to store an invalid source release.");
        var container = await ContainerAsync(ct);
        var blob = container.GetBlobClient($"exports/{release.Scenario}/{release.ReleaseId}.json");
        await using var stream = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(release, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        await blob.UploadAsync(stream, overwrite: true, ct);
        await blob.SetMetadataAsync(new Dictionary<string, string>
        {
            ["sha256"] = Convert.ToHexString(SHA256.HashData(stream.ToArray())).ToLowerInvariant(),
            ["scenario"] = release.Scenario
        }, cancellationToken: ct);
    }
    public async Task<SourceRelease?> LoadReleaseAsync(string scenario, string evidenceId, CancellationToken ct)
    {
        if (!ScenarioCatalog.IsValid(scenario) || evidenceId.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-'))
            throw new InvalidDataException("Invalid synthetic evidence reference.");
        var releaseId = evidenceId.StartsWith("release-", StringComparison.Ordinal) ? evidenceId[8..] : "";
        if (releaseId.Length == 0) return null;
        var container = await ContainerAsync(ct);
        var blob = container.GetBlobClient($"exports/{scenario}/{releaseId}.json");
        if (!await blob.ExistsAsync(ct)) return null;
        var response = await blob.DownloadContentAsync(ct);
        var data = response.Value.Content.ToArray();
        var actualHash = Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();
        if (!response.Value.Details.Metadata.TryGetValue("sha256", out var expectedHash) ||
            !CryptographicOperations.FixedTimeEquals(System.Text.Encoding.ASCII.GetBytes(actualHash), System.Text.Encoding.ASCII.GetBytes(expectedHash)))
            throw new InvalidDataException("Stored source release failed its blob integrity check.");
        var release = JsonSerializer.Deserialize<SourceRelease>(data, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        if (release is null || release.Scenario != scenario || release.ReleaseId != releaseId)
            throw new InvalidDataException("Stored source release identity does not match the case.");
        if (!SyntheticSourceGenerator.Verify(release))
            throw new InvalidDataException("Stored source release failed its evidence fingerprint check.");
        return release;
    }
    public async Task<bool> IsReadyAsync(CancellationToken ct)
    {
        var container = await ContainerAsync(ct);
        if (!(await container.ExistsAsync(ct)).Value) return false;
        await foreach (var _ in container.GetBlobsAsync(traits: Azure.Storage.Blobs.Models.BlobTraits.None,
            states: Azure.Storage.Blobs.Models.BlobStates.None, prefix: "__readiness_probe__", cancellationToken: ct).ConfigureAwait(false)) break;
        return true;
    }
}
