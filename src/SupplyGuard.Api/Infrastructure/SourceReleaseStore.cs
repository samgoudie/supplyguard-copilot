using System.Security.Cryptography;
using System.Text.Json;
using Azure.Identity;
using Azure.Storage.Files.DataLake;
using SupplyGuard.Core;

namespace SupplyGuard.Api.Infrastructure;

public interface ISourceReleaseStore
{
    Task InitializeAsync(CancellationToken ct);
    Task PublishAsync(SourceRelease release, CancellationToken ct);
    Task<SourceRelease?> LoadAsync(string scenario, string releaseId, CancellationToken ct);
    Task<bool> IsReadyAsync(CancellationToken ct);
}

public sealed class ReplaySourceReleaseStore(IConfiguration configuration, IWebHostEnvironment environment) : ISourceReleaseStore
{
    private readonly string _root = Path.GetFullPath(configuration["Replay:SourcePath"] ??
        Path.Combine(environment.ContentRootPath, "App_Data", "source-releases"));
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public Task InitializeAsync(CancellationToken ct)
    {
        Directory.CreateDirectory(_root);
        return Task.CompletedTask;
    }

    public async Task PublishAsync(SourceRelease release, CancellationToken ct)
    {
        if (!SyntheticSourceGenerator.Verify(release))
            throw new InvalidDataException("Refusing to publish an invalid synthetic source release.");
        var path = GetPath(release.Scenario, release.ReleaseId);
        Directory.CreateDirectory(path);
        foreach (var stage in new[] { "raw", "validated", "curated" })
        {
            var directory = Path.Combine(path, stage);
            Directory.CreateDirectory(directory);
            await File.WriteAllBytesAsync(Path.Combine(directory, "source.json"), SourcePublication.SerializeStage(release, stage), ct);
        }
        var stages = new[] { "raw", "validated", "curated" }.ToDictionary(
            stage => stage,
            stage => File.ReadAllBytes(Path.Combine(path, stage, "source.json")));
        var manifest = SourcePublication.CreateManifest(release, stages);
        var manifestBytes = JsonSerializer.SerializeToUtf8Bytes(manifest, Json);
        await File.WriteAllBytesAsync(Path.Combine(path, "manifest.json"), manifestBytes, ct);
        await File.WriteAllTextAsync(Path.Combine(path, "_PUBLISHED"),
            Convert.ToHexString(SHA256.HashData(manifestBytes)).ToLowerInvariant(), ct);
    }

    public async Task<SourceRelease?> LoadAsync(string scenario, string releaseId, CancellationToken ct)
    {
        var path = GetPath(scenario, releaseId);
        if (!File.Exists(Path.Combine(path, "_PUBLISHED"))) return null;
        var marker = await File.ReadAllTextAsync(Path.Combine(path, "_PUBLISHED"), ct);
        var manifestBytes = await File.ReadAllBytesAsync(Path.Combine(path, "manifest.json"), ct);
        if (marker != Convert.ToHexString(SHA256.HashData(manifestBytes)).ToLowerInvariant())
            throw new InvalidDataException("Source release publication marker does not match its manifest.");
        var manifest = JsonSerializer.Deserialize<SourcePublicationManifest>(manifestBytes, Json)
            ?? throw new InvalidDataException("Source release manifest is invalid.");
        if (!SourcePublication.VerifyManifest(manifest) || manifest.ReleaseId != releaseId || manifest.Scenario != scenario)
            throw new InvalidDataException("Source release manifest identity or fingerprint is invalid.");
        SourceRelease? curated = null;
        foreach (var stageName in new[] { "raw", "validated", "curated" })
        {
            var bytes = await File.ReadAllBytesAsync(Path.Combine(path, stageName, "source.json"), ct);
            var stage = JsonSerializer.Deserialize<SourceReleaseStage>(bytes, Json)
                ?? throw new InvalidDataException($"Source release {stageName} stage is invalid.");
            if (!SourcePublication.VerifyStage(stage, manifest, stageName, bytes))
                throw new InvalidDataException($"Source release {stageName} stage failed integrity validation.");
            if (stageName == "curated") curated = stage.Release;
        }
        return curated;
    }

    public Task<bool> IsReadyAsync(CancellationToken ct) => Task.FromResult(Directory.Exists(_root));

    private string GetPath(string scenario, string releaseId)
    {
        if (!ScenarioCatalog.IsValid(scenario) || string.IsNullOrWhiteSpace(releaseId) ||
            releaseId.Length > 128 || releaseId.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-'))
            throw new InvalidDataException("Invalid source release reference.");
        var path = Path.GetFullPath(Path.Combine(_root, scenario, releaseId));
        if (!path.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Source release reference escaped its configured data directory.");
        return path;
    }
}

public sealed class AzureDataLakeSourceReleaseStore(IConfiguration configuration) : ISourceReleaseStore
{
    private readonly Uri _serviceUri = new(configuration["Lake:ServiceUri"]
        ?? throw new InvalidOperationException("Lake:ServiceUri is required in Live profile."));
    private readonly string _fileSystemName = configuration["Lake:FileSystem"]
        ?? throw new InvalidOperationException("Lake:FileSystem is required in Live profile.");
    private readonly DataLakeServiceClient _service = new(
        new Uri(configuration["Lake:ServiceUri"] ?? throw new InvalidOperationException("Lake:ServiceUri is required in Live profile.")),
        new DefaultAzureCredential());
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private DataLakeFileSystemClient FileSystem => _service.GetFileSystemClient(_fileSystemName);

    public async Task InitializeAsync(CancellationToken ct)
    {
        if (!Uri.TryCreate(_serviceUri.ToString(), UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps || !uri.Host.EndsWith(".dfs.core.windows.net", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Lake:ServiceUri must be an HTTPS Azure Data Lake Storage Gen2 DFS endpoint.");
        await FileSystem.CreateIfNotExistsAsync(cancellationToken: ct);
    }

    public async Task PublishAsync(SourceRelease release, CancellationToken ct)
    {
        if (!SyntheticSourceGenerator.Verify(release))
            throw new InvalidDataException("Refusing to publish an invalid synthetic source release.");
        var releasePath = ReleasePath(release.Scenario, release.ReleaseId);
        var root = FileSystem.GetDirectoryClient(releasePath);
        if ((await FileSystem.GetFileClient($"{releasePath}/_PUBLISHED").ExistsAsync(ct)).Value)
            throw new InvalidOperationException("Source release ID is already published.");
        await FileSystem.GetDirectoryClient("releases").CreateIfNotExistsAsync(cancellationToken: ct);
        await FileSystem.GetDirectoryClient($"releases/{release.Scenario}").CreateIfNotExistsAsync(cancellationToken: ct);
        await root.CreateIfNotExistsAsync(cancellationToken: ct);

        var stageDocuments = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        foreach (var stage in new[] { "raw", "validated", "curated" })
        {
            await FileSystem.GetDirectoryClient($"{releasePath}/{stage}").CreateIfNotExistsAsync(cancellationToken: ct);
            var bytes = SourcePublication.SerializeStage(release, stage);
            stageDocuments.Add(stage, bytes);
            var file = FileSystem.GetFileClient($"{releasePath}/{stage}/source.json");
            await UploadAsync(file, bytes, overwrite: true, ct);
        }
        var manifest = SourcePublication.CreateManifest(release, stageDocuments);
        var manifestBytes = JsonSerializer.SerializeToUtf8Bytes(manifest, Json);
        await UploadAsync(FileSystem.GetFileClient($"{releasePath}/manifest.json"), manifestBytes, overwrite: true, ct);
        var marker = JsonSerializer.SerializeToUtf8Bytes(new
        {
            releaseId = release.ReleaseId,
            manifestSha256 = Convert.ToHexString(SHA256.HashData(manifestBytes)).ToLowerInvariant(),
            publishedAt = DateTimeOffset.UtcNow
        }, Json);
        // Publication marker is deliberately the final write: readers ignore partial releases.
        await UploadAsync(FileSystem.GetFileClient($"{releasePath}/_PUBLISHED"), marker, overwrite: false, ct);
    }

    public async Task<SourceRelease?> LoadAsync(string scenario, string releaseId, CancellationToken ct)
    {
        var releasePath = ReleasePath(scenario, releaseId);
        var markerFile = FileSystem.GetFileClient($"{releasePath}/_PUBLISHED");
        if (!(await markerFile.ExistsAsync(ct)).Value) return null;
        var marker = await ReadJsonAsync<PublicationMarker>(markerFile, ct)
            ?? throw new InvalidDataException("Source release publication marker is invalid.");
        var manifestFile = FileSystem.GetFileClient($"{releasePath}/manifest.json");
        var manifestBytes = await ReadBytesAsync(manifestFile, ct);
        if (marker.ReleaseId != releaseId ||
            marker.ManifestSha256 != Convert.ToHexString(SHA256.HashData(manifestBytes)).ToLowerInvariant())
            throw new InvalidDataException("Source release marker does not match its manifest.");
        var manifest = JsonSerializer.Deserialize<SourcePublicationManifest>(manifestBytes, Json)
            ?? throw new InvalidDataException("Source release manifest is invalid.");
        if (!SourcePublication.VerifyManifest(manifest) || manifest.ReleaseId != releaseId || manifest.Scenario != scenario)
            throw new InvalidDataException("Source release manifest identity or hash is invalid.");

        SourceRelease? curated = null;
        foreach (var stageName in new[] { "raw", "validated", "curated" })
        {
            var file = FileSystem.GetFileClient($"{releasePath}/{stageName}/source.json");
            var bytes = await ReadBytesAsync(file, ct);
            var stage = JsonSerializer.Deserialize<SourceReleaseStage>(bytes, Json)
                ?? throw new InvalidDataException($"Source release {stageName} stage is invalid.");
            if (!SourcePublication.VerifyStage(stage, manifest, stageName, bytes))
                throw new InvalidDataException($"Source release {stageName} stage failed integrity validation.");
            if (stageName == "curated") curated = stage.Release;
        }
        return curated;
    }

    public async Task<bool> IsReadyAsync(CancellationToken ct)
    {
        try
        {
            _ = await FileSystem.GetPropertiesAsync(cancellationToken: ct);
            return true;
        }
        catch (Azure.RequestFailedException ex) when (ex.Status == 404) { return false; }
    }

    private async Task<T?> ReadJsonAsync<T>(DataLakeFileClient file, CancellationToken ct) =>
        JsonSerializer.Deserialize<T>(await ReadBytesAsync(file, ct), Json);

    private static async Task<byte[]> ReadBytesAsync(DataLakeFileClient file, CancellationToken ct)
    {
        var response = await file.ReadAsync(ct);
        await using var content = response.Value.Content;
        await using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, ct);
        return buffer.ToArray();
    }

    private static async Task UploadAsync(DataLakeFileClient file, byte[] content, bool overwrite, CancellationToken ct)
    {
        await using var stream = new MemoryStream(content, writable: false);
        await file.UploadAsync(stream, overwrite, ct);
    }

    private string ReleasePath(string scenario, string releaseId)
    {
        if (!ScenarioCatalog.IsValid(scenario) || string.IsNullOrWhiteSpace(releaseId) ||
            releaseId.Length > 128 || releaseId.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-'))
            throw new InvalidDataException("Invalid source release reference.");
        return $"releases/{scenario}/{releaseId}";
    }

    private sealed record PublicationMarker(string ReleaseId, string ManifestSha256, DateTimeOffset PublishedAt);
}
