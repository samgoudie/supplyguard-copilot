using System.Security.Cryptography;
using System.Text.Json;
using SupplyGuard.Core;
using Xunit;

namespace SupplyGuard.Core.Tests;

public sealed class FabricScenarioDataTests
{
    private static readonly DateTimeOffset AsOf = new(2026, 10, 26, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Now = AsOf.AddHours(10);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    [Fact]
    public void FullPublicationBindsAllFiftyMedicinesToOneRelease()
    {
        var (manifest, payload) = Package();
        var validatedManifest = FabricScenarioData.ParseManifest(JsonSerializer.SerializeToUtf8Bytes(manifest, Json));
        var data = FabricScenarioData.Parse(validatedManifest, payload, Now);
        Assert.Equal(50, data.Release.Medicines.Count);
        Assert.Equal(manifest.ReleaseId, data.Source.ReleaseId);
        Assert.Equal("Fabric", data.Source.Provider);
        Assert.Contains("not connected business feeds", data.Source.Detail);
    }

    [Fact]
    public void MissingPartialPilotOrUnsafeManifestIsRejected()
    {
        var (manifest, _) = Package();
        foreach (var invalid in new[] { manifest with { RunMode = "pilot" },
            manifest with { PrivateReadWriteVerified = false },
            manifest with { BlobName = "../outside.json" }, manifest with { ServingBytes = 5_000_000 },
            manifest with { Sha256 = "" }, manifest with { WorkspaceId = "not-a-guid" } })
            Assert.Throws<InvalidDataException>(() =>
                FabricScenarioData.ParseManifest(JsonSerializer.SerializeToUtf8Bytes(invalid, Json)));
    }

    [Fact]
    public void CorruptionAndManifestPayloadDisagreementAreRejected()
    {
        var (manifest, payload) = Package();
        var damaged = (byte[])payload.Clone();
        damaged[10] ^= 1;
        Assert.Throws<InvalidDataException>(() => FabricScenarioData.Parse(manifest, damaged, Now));
        Assert.Throws<InvalidDataException>(() => FabricScenarioData.Parse(manifest with { ServingBytes = payload.Length + 1 }, payload, Now));
        Assert.Throws<InvalidDataException>(() => FabricScenarioData.Parse(manifest with { SourceHash = new string('b', 64) }, payload, Now));
        Assert.Throws<InvalidDataException>(() => FabricScenarioData.Parse(manifest with
        {
            RowCounts = new Dictionary<string, long>(manifest.RowCounts) { ["inventory_daily"] = 1 }
        }, payload, Now));
    }

    [Fact]
    public void StaleFutureOrBackdatedPublicationCannotBeUsed()
    {
        var (manifest, payload) = Package();
        Assert.Throws<InvalidDataException>(() => FabricScenarioData.Parse(manifest, payload, AsOf.AddHours(24).AddSeconds(1)));
        Assert.Throws<InvalidDataException>(() => FabricScenarioData.Parse(manifest, payload, AsOf.AddMinutes(-6)));
        var data = FabricScenarioData.Parse(manifest, payload, Now);
        Assert.Throws<InvalidDataException>(() => data.CreateSource("MED-7000", AsOf.AddDays(2)));
    }

    [Fact]
    public void RehashedButIncoherentFactsAndForecastsAreRejected()
    {
        var release = Fixture();
        foreach (var invalid in new[]
        {
            release with { Medicines = release.Medicines.Take(6).ToArray() },
            release with { Config = release.Config with { Sites = 2 } },
            release with { Medicines = release.Medicines.Select(x => x with { Stock = x.Stock with { DaysCover = 999 } }).ToArray() },
            release with { Medicines = release.Medicines.Select(x => x with
            {
                Outlook = x.Outlook with { Forecast = x.Outlook.Forecast.Select(w => w with { NetStock = 99999 }).ToArray() }
            }).ToArray() }
        })
        {
            var (manifest, payload) = Package(invalid);
            Assert.Throws<InvalidDataException>(() => FabricScenarioData.Parse(manifest, payload, Now));
        }
    }

    [Fact]
    public void EveryMedicineCreatesUniqueVerifiedCaseSourcesWithImmutableDatasetProvenance()
    {
        var (manifest, payload) = Package();
        var data = FabricScenarioData.Parse(manifest, payload, Now);
        var ids = new HashSet<string>();
        foreach (var medicine in data.Release.Medicines)
        {
            var source = data.CreateSource(medicine.Id, Now);
            Assert.True(ids.Add(source.ReleaseId));
            Assert.True(SyntheticSourceGenerator.Verify(source));
            Assert.Equal(medicine.Product, source.Product);
            Assert.Equal(medicine.Stock, source.Stock);
            Assert.Equal(AsOf, source.Stock.ObservedAt);
            Assert.All(source.Evidence, x => { Assert.Contains(manifest.ReleaseId, x.Source); Assert.Contains(manifest.Sha256, x.Source); });
            var stages = new[] { "raw", "validated", "curated" }.ToDictionary(x => x, x => SourcePublication.SerializeStage(source, x));
            Assert.True(SourcePublication.VerifyManifest(SourcePublication.CreateManifest(source, stages)));
        }
        Assert.NotEqual(data.CreateSource("MED-7000", Now).ReleaseId, data.CreateSource("MED-7000", Now).ReleaseId);
        Assert.Throws<ArgumentException>(() => data.CreateSource("not-in-dataset", Now));
        Assert.Throws<ArgumentException>(() => SyntheticSourceGenerator.Create(FabricScenarioData.ScenarioId, Now));
    }

    private static (FabricServingManifest Manifest, byte[] Payload) Package(FabricServingRelease? release = null)
    {
        release ??= Fixture();
        var payload = JsonSerializer.SerializeToUtf8Bytes(release, Json);
        return (new FabricServingManifest(1, FabricScenarioData.ScenarioId, release.ReleaseId,
            $"release-{release.ReleaseId}.json", Convert.ToHexString(SHA256.HashData(payload)).ToLowerInvariant(),
            release.AsOf, release.SourceHash, release.PublishedAt, release.WorkspaceId, release.LakehouseId,
            "full", payload.Length, release.RowCounts, true), payload);
    }

    private static FabricServingRelease Fixture()
    {
        var medicines = Enumerable.Range(0, 50).Select(i =>
        {
            var id = $"MED-{7000 + i}";
            var product = new ProductInfo(id, $"Generated medicine {i}", "20 mg", "tablet", "oral");
            var history = Enumerable.Range(0, 26).Select(w => new DemandHistoryWeek(AsOf.AddDays(-7 * (26 - w)), 70, 70, 3)).ToArray();
            var forecast = Enumerable.Range(1, 26).Select(w => new SupplyForecastWeek(w, AsOf.AddDays(7 * w),
                70, 60, 80, 70, 100, 100 - w * 10, 100 + w * 10)).ToArray();
            var outlook = new SupplyOutlook("Generated fixture", AsOf, history, forecast,
                [new(6, 3, 10, 12), new(8, 3, 11, 13)], 0, "Generated records, not clinical guidance.");
            return new FabricMedicine(id, product, new StockInfo(100, 10, 10, AsOf), outlook,
                Enumerable.Range(1, 5).Select(s => new CandidateInfo($"supplier-{s}", $"Generated supplier {s}",
                    id, "20 mg", "tablet", "oral", 100, 3, AsOf, false, "")).ToArray(),
                Enumerable.Range(1, 5).Select(r => new AllocationInfo($"Generated region {r}", 10, 0)).ToArray());
        }).ToArray();
        var hash = new string('a', 64);
        return new FabricServingRelease(1, FabricScenarioData.ScenarioId, "sg-012345678901234567890123", hash,
            AsOf, AsOf.AddHours(9), "11111111-1111-1111-1111-111111111111", "22222222-2222-2222-2222-222222222222",
            new FabricScenarioConfig("2026-10-26", hash, 50, 10, 5, 1095, 246494), medicines,
            new Dictionary<string, long>
            {
                ["inventory_daily"] = 547500, ["demand_daily"] = 547500, ["supplier_daily"] = 273750,
                ["products"] = 50, ["sites"] = 10, ["suppliers"] = 5, ["forecast_weekly"] = 13000,
                ["orders"] = 100, ["receipts"] = 100, ["scenario_events"] = 5, ["weekly_demand"] = 78000,
                ["forecast_evaluation"] = 100, ["risk_by_site"] = 500, ["supplier_performance"] = 250
            });
    }
}
