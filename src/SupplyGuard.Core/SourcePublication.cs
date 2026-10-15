using System.Security.Cryptography;
using System.Text.Json;

namespace SupplyGuard.Core;

public static class SourcePublication
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly string[] RequiredStages = ["raw", "validated", "curated"];

    public static byte[] SerializeStage(SourceRelease release, string stage)
    {
        if (!RequiredStages.Contains(stage, StringComparer.Ordinal))
            throw new ArgumentException("Unknown source publication stage.", nameof(stage));
        return JsonSerializer.SerializeToUtf8Bytes(
            new SourceReleaseStage(release.ReleaseId, stage, stage switch
            {
                "raw" => "synthetic-source-captured",
                "validated" => "synthetic-source-validation-passed",
                "curated" => "canonical-source-release",
                _ => throw new ArgumentOutOfRangeException(nameof(stage))
            }, release.Hash, release), Json);
    }

    public static SourcePublicationManifest CreateManifest(SourceRelease release,
        IReadOnlyDictionary<string, byte[]> stageDocuments)
    {
        if (!SyntheticSourceGenerator.Verify(release))
            throw new InvalidDataException("Source release fingerprint is invalid.");
        if (stageDocuments.Count != RequiredStages.Length ||
            RequiredStages.Any(stage => !stageDocuments.ContainsKey(stage)))
            throw new InvalidDataException("Publication requires raw, validated and curated stage documents.");

        var artifacts = RequiredStages.Select(stage => new SourcePublicationArtifact(
            $"{release.ReleaseId}/{stage}/source.json",
            Convert.ToHexString(SHA256.HashData(stageDocuments[stage])).ToLowerInvariant())).ToArray();
        var manifest = new SourcePublicationManifest(release.ReleaseId, release.Scenario, release.Hash,
            release.PublishedAt, artifacts, "");
        return manifest with { ManifestHash = ManifestHash(manifest) };
    }

    public static bool VerifyManifest(SourcePublicationManifest manifest)
    {
        if (manifest is null || string.IsNullOrWhiteSpace(manifest.ReleaseId) ||
            !ScenarioCatalog.IsValid(manifest.Scenario) ||
            manifest.Artifacts is null || manifest.Artifacts.Count != RequiredStages.Length ||
            manifest.Artifacts.Select(a => a.Path).Distinct(StringComparer.Ordinal).Count() != RequiredStages.Length)
            return false;
        var stages = manifest.Artifacts.Select(a => a.Path.Split('/')).ToArray();
        if (stages.Any(p => p.Length != 3 || p[0] != manifest.ReleaseId || p[2] != "source.json") ||
            !RequiredStages.Order(StringComparer.Ordinal).SequenceEqual(
                stages.Select(p => p[1]).Order(StringComparer.Ordinal), StringComparer.Ordinal))
            return false;
        return manifest.ManifestHash == ManifestHash(manifest);
    }

    public static bool VerifyStage(SourceReleaseStage stage, SourcePublicationManifest manifest, string expectedStage, byte[] content)
    {
        var path = $"{manifest.ReleaseId}/{expectedStage}/source.json";
        var artifact = manifest.Artifacts.SingleOrDefault(a => a.Path == path);
        return artifact is not null &&
               stage.ReleaseId == manifest.ReleaseId &&
               stage.Stage == expectedStage &&
               stage.ValidationStatus == (expectedStage switch
               {
                   "raw" => "synthetic-source-captured",
                   "validated" => "synthetic-source-validation-passed",
                   "curated" => "canonical-source-release",
                   _ => ""
               }) &&
               stage.SourceHash == manifest.SourceHash &&
               stage.Release.ReleaseId == manifest.ReleaseId &&
               stage.Release.Scenario == manifest.Scenario &&
               stage.Release.Hash == manifest.SourceHash &&
               SyntheticSourceGenerator.Verify(stage.Release) &&
               artifact.Sha256 == Convert.ToHexString(SHA256.HashData(content)).ToLowerInvariant();
    }

    public static string ManifestHash(SourcePublicationManifest manifest) =>
        SupplyRules.Hash(new
        {
            manifest.ReleaseId,
            manifest.Scenario,
            manifest.SourceHash,
            manifest.PublishedAt,
            manifest.Artifacts
        });
}
