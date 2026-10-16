using SupplyGuard.Core;
using Xunit;

namespace SupplyGuard.Core.Tests;

public sealed class RulesTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 15, 12, 0, 0, TimeSpan.Zero);
    private static readonly ProductInfo Requested = new("P1", "Medicine", "20 mg", "tablet", "oral");

    [Fact]
    public void AllocationConservesStockAndCapsEachRegion()
    {
        var allocation = SupplyRules.Allocate([("North", 5), ("South", 7)], 8);
        Assert.Equal(new[] { 5, 3 }, allocation.Select(a => a.Allocated));
        Assert.Equal(8, allocation.Sum(a => a.Allocated));
        Assert.All(allocation, a => Assert.InRange(a.Allocated, 0, a.Demand));
    }

    [Theory]
    [InlineData(-1, 10)]
    [InlineData(2, -1)]
    public void AllocationRejectsNegativeInputs(int stock, int demand)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => SupplyRules.Allocate([("North", demand)], stock));
    }

    [Fact]
    public void CandidateAssessmentRejectsStaleAndIncompatibleEvidence()
    {
        var candidates = new[]
        {
            new CandidateInfo("fresh", "S1", "P1", "20 mg", "tablet", "oral", 10, 1, Now, false, ""),
            new CandidateInfo("stale", "S2", "P1", "20 mg", "tablet", "oral", 10, 1, Now.AddDays(-2), false, ""),
            new CandidateInfo("wrong", "S3", "P1", "20 mg", "capsule", "oral", 10, 1, Now, false, "")
        };
        var result = SupplyRules.AssessCandidates(Requested, candidates, Now, TimeSpan.FromHours(24));
        Assert.True(result[0].Eligible);
        Assert.False(result[1].Eligible);
        Assert.Contains("stale", result[1].Reason);
        Assert.False(result[2].Eligible);
        Assert.Contains("incompatible", result[2].Reason);
    }

    [Fact]
    public void ApprovalProposalAndEvidenceFingerprintAreBound()
    {
        var source = SyntheticSourceGenerator.Create("normal-shortage", Now);
        var candidates = SupplyRules.AssessCandidates(source.Product, source.Suppliers, Now, TimeSpan.FromHours(24));
        var allocation = SupplyRules.Allocate(source.RegionalDemand.Select(d => (d.Region, d.Demand)).ToArray(),
            candidates.Where(c => c.Eligible).Sum(c => c.AvailableUnits));
        var forecast = new ForecastInfo((int)Math.Ceiling(source.Stock.OnHand / source.Stock.DailyDemand), "moderate", "Synthetic balance");
        var criticality = SupplyRules.ScoreCriticality(source.Stock.DaysCover, 4, source.RegionalDemand.Count);
        var proposal = SupplyRules.BuildProposal(3, "plan", new
        {
            sourceHash = source.Hash, Forecast = forecast, Criticality = criticality, Candidates = candidates, Allocation = allocation
        }, Now, TimeSpan.FromHours(1));
        var item = new SupplyCase("case", "case", source.Product, "normal-shortage", "approved", 4, Now, Now,
            source.Stock, [], forecast, criticality, candidates, allocation, null, proposal,
            new ApprovalInfo("approved", "allowed", Now, "yes"), null, source.Evidence, [], new MetricsInfo(0, 0, 0, 0, 0), null);
        Assert.True(SupplyRules.CanExecute(item, 4, proposal.Hash, Now.AddMinutes(1)));
        Assert.False(SupplyRules.CanExecute(item with { Evidence = [source.Evidence[0] with { Hash = "changed" }, source.Evidence[1]] },
            4, proposal.Hash, Now.AddMinutes(1)));
        Assert.False(SupplyRules.CanExecute(item, 4, "tampered", Now.AddMinutes(1)));
        Assert.False(SupplyRules.CanExecute(item with { Proposal = proposal with { ExpiresAt = Now } },
            4, proposal.Hash, Now.AddMinutes(1)));
        Assert.False(SupplyRules.CanExecute(item, 3, proposal.Hash, Now.AddMinutes(1)));
        Assert.False(SupplyRules.CanExecute(item with { Receipt = new ReceiptInfo("old", Now, true) },
            4, proposal.Hash, Now.AddMinutes(1)));
    }

    [Fact]
    public void ReplayScenariosProduceDeterministicSyntheticInputs()
    {
        foreach (var scenario in ScenarioCatalog.All)
        {
            var a = SyntheticSourceGenerator.Create(scenario.Id, Now);
            var b = SyntheticSourceGenerator.Create(scenario.Id, Now);
            Assert.Equal(a.Hash, b.Hash);
            Assert.True(SyntheticSourceGenerator.Verify(a));
            Assert.All(a.Evidence, evidence => Assert.Equal(a.Hash, evidence.Hash));
            Assert.False(SyntheticSourceGenerator.Verify(a with { Stock = a.Stock with { OnHand = a.Stock.OnHand + 1 } }));
        }
    }

    [Fact]
    public void MedicineCatalogCreatesDistinctVerifiedSyntheticReleases()
    {
        Assert.Equal(6, MedicineCatalog.All.Count);
        Assert.Equal(6, MedicineCatalog.All.Select(medicine => medicine.Product.Code).Distinct().Count());
        Assert.Equal(6, MedicineCatalog.All.Select(medicine => medicine.Product.Name).Distinct().Count());

        foreach (var medicine in MedicineCatalog.All)
        {
            var release = SyntheticSourceGenerator.Create("normal-shortage", Now, medicine.Id);
            Assert.Equal(medicine.Product, release.Product);
            Assert.Equal(medicine.OnHand, release.Stock.OnHand);
            Assert.Equal(medicine.DailyDemand, release.Stock.DailyDemand);
            Assert.All(release.Suppliers, supplier => Assert.Equal(medicine.Product.Code, supplier.ProductCode));
            Assert.True(SyntheticSourceGenerator.Verify(release));
        }
    }

    [Fact]
    public void ScenarioReleasesApplyStaleIncompatibleAndNoAlternativeRules()
    {
        foreach (var scenario in new[] { "stale-supplier", "incompatible-formulation", "no-alternative" })
        {
            var release = SyntheticSourceGenerator.Create(scenario, Now);
            var assessed = SupplyRules.AssessCandidates(release.Product, release.Suppliers, Now, TimeSpan.FromHours(24));
            Assert.DoesNotContain(assessed, candidate => candidate.Eligible);
        }
        var normal = SyntheticSourceGenerator.Create("normal-shortage", Now);
        Assert.Contains(SupplyRules.AssessCandidates(normal.Product, normal.Suppliers, Now, TimeSpan.FromHours(24)),
            candidate => candidate.Eligible);
    }

    [Fact]
    public void SourcePublicationManifestBindsThreeStagesAndRejectsTampering()
    {
        var release = SyntheticSourceGenerator.Create("normal-shortage", Now);
        var documents = new[] { "raw", "validated", "curated" }
            .ToDictionary(stage => stage, stage => SourcePublication.SerializeStage(release, stage));
        var manifest = SourcePublication.CreateManifest(release, documents);

        Assert.True(SourcePublication.VerifyManifest(manifest));
        Assert.Equal(new[] { "curated", "raw", "validated" },
            manifest.Artifacts.Select(a => a.Path.Split('/')[1]).Order().ToArray());
        foreach (var stage in documents.Keys)
        {
            var record = System.Text.Json.JsonSerializer.Deserialize<SourceReleaseStage>(documents[stage],
                new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web))!;
            Assert.True(SourcePublication.VerifyStage(record, manifest, stage, documents[stage]));
            var changed = documents[stage].Concat(new byte[] { 0 }).ToArray();
            Assert.False(SourcePublication.VerifyStage(record, manifest, stage, changed));
        }
        Assert.False(SourcePublication.VerifyManifest(manifest with { SourceHash = "tampered" }));
        Assert.False(SourcePublication.VerifyManifest(manifest with
        {
            Artifacts = [manifest.Artifacts[0], manifest.Artifacts[1], manifest.Artifacts[1]]
        }));
    }

    [Fact]
    public void OutputValidationRejectsOverspendAndUnknownSupplier()
    {
        var source = SyntheticSourceGenerator.Create("normal-shortage", Now);
        var output = new AgentOutput(new ForecastInfo(1, "high", "model"), new CriticalityInfo(90, "critical", []),
            [new CandidateInfo("not-in-release", "other", "P", "s", "f", "r", 2, 1, Now, true, "")],
            [new AllocationInfo("North", 10, 200)], new CommunicationInfo("English", "Norwegian"), "summary", []);
        Assert.Throws<InvalidDataException>(() => SupplyRules.ValidateOutput(output, source));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(2000, true)]
    [InlineData(2001, false)]
    public void CommunicationCharacterLimitIsEnforcedWithoutRelaxingProductBinding(int length, bool valid)
    {
        var source = SyntheticSourceGenerator.Create("normal-shortage", DateTimeOffset.UtcNow);
        var candidates = SupplyRules.AssessCandidates(source.Product, source.Suppliers, DateTimeOffset.UtcNow, TimeSpan.FromHours(24));
        var draft = length == 0 ? "" : source.Product.Name.PadRight(length, '.');
        var output = new AgentOutput(new ForecastInfo(4, "moderate", "Deterministic inventory balance"),
            SupplyRules.ScoreCriticality(source.Stock.DaysCover, 4, source.RegionalDemand.Count),
            candidates, SupplyRules.Allocate(source.RegionalDemand.Select(x => (x.Region, x.Demand)).ToArray(),
                candidates.Where(x => x.Eligible).Sum(x => x.AvailableUnits)),
            new CommunicationInfo(draft, draft), "Synthetic analysis", ["supplier_catalogue"]);
        if (valid)
        {
            SupplyRules.ValidateOutput(output, source);
            var translated = output with { Communication = output.Communication with { Norwegian = "Amoksicillin" } };
            Assert.Contains("exact source product name",
                Assert.Throws<InvalidDataException>(() => SupplyRules.ValidateOutput(translated, source)).Message);
        }
        else
            Assert.Contains("1-2000 characters",
                Assert.Throws<InvalidDataException>(() => SupplyRules.ValidateOutput(output, source)).Message);
    }

}
