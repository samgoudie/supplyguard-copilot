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
    public void OldSyntheticSnapshotRemainsUsableWithoutRestampingButFuturePublicationIsRejected()
    {
        var (manifest, payload) = Package();
        var old = AsOf.AddYears(2);
        var snapshot = FabricScenarioData.Parse(manifest, payload, old);
        var source = snapshot.CreateSource("MED-7000", old);
        Assert.Equal(AsOf, snapshot.Source.ObservedAt);
        Assert.Equal(AsOf, source.Stock.ObservedAt);
        Assert.True(SyntheticSourceGenerator.Verify(source));
        Assert.Throws<InvalidDataException>(() => FabricScenarioData.Parse(manifest, payload, AsOf.AddMinutes(-6)));
    }

    [Fact]
    public void IntradaySnapshotAndRepublishedPayloadPreserveOriginalObservationDatesIndefinitely()
    {
        var snapshot = AsOf.AddHours(16);
        var release = PlanningFixture();
        release = release with
        {
            AsOf = snapshot, PublishedAt = snapshot.AddMinutes(30),
            Medicines = release.Medicines.Select(m => m with
            {
                Stock = m.Stock with { ObservedAt = snapshot },
                Outlook = m.Outlook with { AsOf = snapshot,
                    Forecast = m.Outlook.Forecast.Select(w => w with { WeekEnding = w.WeekEnding.AddHours(16) }).ToArray() },
                Planning = m.Planning! with {
                    Receipts = m.Planning.Receipts.Select(r => r with { ExpectedAt = r.ExpectedAt.AddHours(16) }).ToArray() }
            }).ToArray()
        };
        var (manifest, payload) = Package(release);
        var nextMorning = AsOf.AddDays(1).AddHours(4);
        var data = FabricScenarioData.Parse(manifest, payload, nextMorning);
        Assert.Equal(snapshot, data.Source.ObservedAt);
        Assert.NotNull(SupplyRules.ProjectForecast(data.CreateSource(data.Release.Medicines[0].Id, nextMorning)));
        Assert.Equal(snapshot, FabricScenarioData.Parse(manifest, payload, snapshot.AddYears(2)).Source.ObservedAt);
        var (republished, unchangedStock) = Package(release with { PublishedAt = snapshot.AddHours(23) });
        Assert.Equal(snapshot,
            FabricScenarioData.Parse(republished, unchangedStock, snapshot.AddYears(2)).Source.ObservedAt);
    }

    [Fact]
    public void OldSyntheticCaseUsesSnapshotSupplierEvidenceWithoutAnApprovalDeadline()
    {
        var (manifest, payload) = Package();
        var now = AsOf.AddYears(2);
        var source = FabricScenarioData.Parse(manifest, payload, now).CreateSource("MED-7000", now);
        var candidates = SupplyRules.AssessCandidates(source.Product, source.Suppliers,
            SupplyRules.EvidenceTime(source.Scenario, source.Stock.ObservedAt, now), TimeSpan.FromHours(24));
        Assert.Contains(candidates, c => c.Eligible);
        var allocation = SupplyRules.Allocate(source.RegionalDemand.Select(d => (d.Region, d.Demand)).ToArray(),
            candidates.Where(c => c.Eligible).Sum(c => c.AvailableUnits));
        var forecast = SupplyRules.ProjectForecast(source);
        var criticality = SupplyRules.ScoreCriticality(source.Stock.DaysCover, 4, source.RegionalDemand.Count);
        SupplyRules.ValidateOutput(new AgentOutput(forecast, criticality, candidates, allocation,
            new CommunicationInfo(source.Product.Name, source.Product.Name), "Synthetic snapshot", [],
            [
                new SpecialistInfo("Prediction", "completed", "Rule-based replay.", "Replay · rule-based"),
                new SpecialistInfo("Criticality", "completed", "Rule-based replay.", "Replay · rule-based"),
                new SpecialistInfo("Sourcing", "completed", "Rule-based replay.", "Replay · rule-based"),
                new SpecialistInfo("Allocation", "completed", "Rule-based replay.", "Replay · rule-based"),
                new SpecialistInfo("Communication", "completed", "Rule-based replay.", "Replay · rule-based")
            ]), source);
        var proposal = SupplyRules.BuildProposal(3, "Snapshot plan", new
        {
            sourceHash = source.Hash, Forecast = forecast, Criticality = criticality, Candidates = candidates, Allocation = allocation
        });
        var item = new SupplyCase("snapshot-case", "Snapshot case", source.Product, source.Scenario, "approved", 4,
            now, now, source.Stock, [], forecast, criticality, candidates, allocation, null, proposal,
            new ApprovalInfo("approved", "reviewer", now, "Reviewed"), null, source.Evidence, [],
            new MetricsInfo(0, 0, 0, 0, 0), null);
        Assert.True(SupplyRules.CanExecute(item, 4, proposal.Hash, now.AddMinutes(1)));
        Assert.Equal(DateTimeOffset.MaxValue, proposal.ExpiresAt);
        Assert.True(SupplyRules.CanExecute(item, 4, proposal.Hash, now.AddHours(2)));
        Assert.False(SupplyRules.StockEvidenceIsUsable(source.Scenario, now.AddMinutes(6), now));
        Assert.True(SupplyRules.StockEvidenceIsUsable("normal-shortage", AsOf, now));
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

    [Fact]
    public void PriceShockSourceIsCaseSpecificAndRequiresAForecastShortfallWithinNinetyDays()
    {
        var release = Fixture();
        var medicine = release.Medicines[0];
        var forecast = Enumerable.Range(1, 26).Select(week =>
        {
            var netStock = 100m - 70m * week;
            return new SupplyForecastWeek(week, AsOf.AddDays(week * 7), 70, 60, 80, 0,
                netStock, netStock - 10, netStock + 10);
        }).ToArray();
        var suppliers = medicine.Suppliers.Select((supplier, index) => supplier with
        {
            AvailableUnits = index == 0 ? 100 : 50,
            Quote = index == 0 ? new SupplierQuote("GBP", 10m, 13m) : null
        }).ToArray();
        release = release with
        {
            Medicines = release.Medicines.Select(item => item.Id == medicine.Id
                ? item with { Suppliers = suppliers, Outlook = item.Outlook with { Forecast = forecast } }
                : item).ToArray()
        };
        var (manifest, payload) = Package(release);
        var data = FabricScenarioData.Parse(manifest, payload, Now);

        var source = data.CreatePriceShockSource(medicine.Id, Now);
        var stocked = source.Suppliers.Where(supplier => supplier.AvailableUnits > 0).ToArray();

        Assert.Equal(FabricScenarioData.ScenarioId, source.Scenario);
        Assert.StartsWith(FabricScenarioData.PriceShockReleasePrefix, source.ReleaseId, StringComparison.Ordinal);
        Assert.Single(stocked);
        Assert.Equal("supplier-1", stocked[0].Id);
        Assert.Equal(100, stocked[0].AvailableUnits);
        var quote = stocked[0].Quote ?? throw new InvalidOperationException("The selected supplier should have a scenario quote.");
        Assert.Equal(10m, quote.UsualUnitPrice);
        Assert.Equal(30m, quote.OfferedUnitPrice);
        Assert.Equal(100, data.Release.Medicines[0].Suppliers[0].AvailableUnits);
        Assert.Equal(13m, data.Release.Medicines[0].Suppliers[0].Quote!.OfferedUnitPrice);
        Assert.All(source.Suppliers.Where(supplier => supplier.Id != stocked[0].Id), supplier =>
        {
            Assert.Equal(0, supplier.AvailableUnits);
            Assert.Null(supplier.Quote);
        });
        Assert.Equal(14, SupplyRules.ProjectForecast(source).DaysUntilStockout);
        Assert.True(SyntheticSourceGenerator.Verify(source));
        Assert.Contains(source.Evidence, evidence => evidence.Label == "Synthetic supplier price-shock case source");

        var reason = SupplyRules.PriceShockReviewReason(source);
        Assert.NotNull(reason);
        Assert.Contains("Human review required", reason);
        Assert.Contains("£30", reason);
        Assert.Contains("£10", reason);
        Assert.Contains("scenario assumptions", reason);
        Assert.Null(SupplyRules.PriceShockReviewReason(data.CreateSource(medicine.Id, Now)));
        Assert.Throws<InvalidDataException>(() => SupplyRules.PriceShockReviewReason(source with
        {
            Suppliers = source.Suppliers.Select((supplier, index) => index == 1
                ? supplier with { AvailableUnits = 1 }
                : supplier).ToArray()
        }));

        var noShortfall = data.CreateSource("MED-7001", Now);
        Assert.Throws<ArgumentException>(() => data.CreatePriceShockSource(noShortfall.Product.Code, Now));
    }

    [Fact]
    public void ExplicitHistoricalMetadataPreservesDatesAndIntegrityWithoutInventingAnExpiry()
    {
        var (manifest, payload) = Package();
        var old = AsOf.AddDays(2);
        var data = FabricScenarioData.ParseHistorical(manifest, payload, old);
        Assert.Equal("historical", data.HistoricalSource(old).Health);
        Assert.Equal(AsOf, data.HistoricalSource(old).ObservedAt);
        payload[10] ^= 1;
        Assert.Throws<InvalidDataException>(() => FabricScenarioData.ParseHistorical(manifest, payload, old));
        var (futureManifest, futurePayload) = Package();
        Assert.Throws<InvalidDataException>(() => FabricScenarioData.ParseHistorical(futureManifest, futurePayload, AsOf.AddMinutes(-6)));
        var (backdatedManifest, backdatedPayload) = Package(Fixture() with { PublishedAt = AsOf.AddMinutes(-1) });
        Assert.Throws<InvalidDataException>(() => FabricScenarioData.ParseHistorical(backdatedManifest, backdatedPayload, old));
    }

    [Fact]
    public void NewCasesUseReceiptAwareForecastsAndBindThemToTheirSourceFingerprint()
    {
        var release = Fixture();
        release = release with { Medicines = release.Medicines.Select(m => m with
        {
            Stock = new StockInfo(14, 2, 7, AsOf),
            Outlook = m.Outlook with { Forecast = Enumerable.Range(1, 26).Select(w =>
                new SupplyForecastWeek(w, AsOf.AddDays(w * 7), 14, 12, 16, 12, 14 - 2 * w, 14 - 4 * w, 14)).ToArray() }
        }).ToArray() };
        var (manifest, payload) = Package(release);
        var source = FabricScenarioData.Parse(manifest, payload, Now).CreateSource("MED-7000", Now);
        var projection = SupplyRules.ProjectForecast(source);
        Assert.Equal(49, projection.DaysUntilStockout);
        Assert.Equal("moderate", projection.Risk);
        Assert.NotEqual(source.Stock.DaysCover, projection.DaysUntilStockout);
        Assert.True(SyntheticSourceGenerator.Verify(source));
        Assert.False(SyntheticSourceGenerator.Verify(source with { Outlook = null }));
        var (stableManifest, stablePayload) = Package();
        var stable = FabricScenarioData.Parse(stableManifest, stablePayload, Now).CreateSource("MED-7000", Now);
        Assert.Null(SupplyRules.ProjectForecast(stable).DaysUntilStockout);
    }

    [Fact]
    public void VersionTwoRequiresKnownDatedPlanningEvidenceAndReconciledReceipts()
    {
        var release = PlanningFixture();
        var (manifest, payload) = Package(release);
        Assert.Equal(2, FabricScenarioData.ParseManifest(JsonSerializer.SerializeToUtf8Bytes(manifest, Json)).SchemaVersion);
        Assert.NotNull(FabricScenarioData.Parse(manifest, payload, Now).Release.Medicines[0].Planning);
        foreach (var invalid in new[]
        {
            release with { Medicines = release.Medicines.Select(m => m with { Planning = null }).ToArray() },
            release with { Medicines = release.Medicines.Select(m => m with { Planning = m.Planning! with
            {
                Signals = [new("future", "notice", "Not known yet", AsOf.AddDays(1), AsOf.AddDays(7), AsOf.AddDays(21), 0, 1)]
            } }).ToArray() },
            release with { Medicines = release.Medicines.Select(m => m with { Planning = m.Planning! with
            {
                Receipts = m.Planning.Receipts.Select(r => r with { Units = r.Units + 1 }).ToArray()
            } }).ToArray() }
        })
        {
            var (badManifest, badPayload) = Package(invalid);
            Assert.Throws<InvalidDataException>(() => FabricScenarioData.ParseHistorical(badManifest, badPayload, Now));
        }
    }

    private static FabricServingRelease PlanningFixture()
    {
        var release = Fixture();
        var counts = new Dictionary<string, long>(release.RowCounts) { ["supply_signals"] = 1, ["planned_receipts"] = 1300 };
        return release with
        {
            SchemaVersion = 2, RowCounts = counts, Medicines = release.Medicines.Select((m, i) => m with
            {
                Planning = new SupplyPlanningInfo(i == 0 ? [new("notice", "manufacturer-notice", "Synthetic future notice",
                    AsOf.AddDays(-1), AsOf.AddDays(28), AsOf.AddDays(56), 1, 1)] : [],
                    m.Outlook.Forecast.Select(w => new SupplyReceiptInfo($"receipt-{w.Week}", w.WeekEnding, w.PlannedReceipts, "assumed", AsOf)).ToArray(),
                    28, "Illustrative sourcing allowance, not a commitment.")
            }).ToArray()
        };
    }

    private static (FabricServingManifest Manifest, byte[] Payload) Package(FabricServingRelease? release = null)
    {
        release ??= Fixture();
        var payload = JsonSerializer.SerializeToUtf8Bytes(release, Json);
        return (new FabricServingManifest(release.SchemaVersion, FabricScenarioData.ScenarioId, release.ReleaseId,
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
