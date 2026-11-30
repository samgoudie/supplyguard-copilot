using System.Text.Json;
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
    public void CriticalityCountsOnlyRegionsWithProjectedShortfall()
    {
        var noShortfall = SupplyRules.ScoreCriticality(15, 4,
        [
            new AllocationInfo("North", 0, 0),
            new AllocationInfo("Central", 0, 0),
            new AllocationInfo("West", 0, 0),
            new AllocationInfo("East", 0, 0),
            new AllocationInfo("South", 0, 0)
        ]);
        var oneShortfall = SupplyRules.ScoreCriticality(15, 4,
        [
            new AllocationInfo("North", 12, 12),
            new AllocationInfo("Central", 0, 0),
            new AllocationInfo("West", 0, 0),
            new AllocationInfo("East", 0, 0),
            new AllocationInfo("South", 0, 0)
        ]);

        Assert.Equal(40, noShortfall.Score);
        Assert.Equal("moderate", noShortfall.Level);
        Assert.Contains("0 regions with projected shortfall.", noShortfall.Factors);
        Assert.Equal(45, oneShortfall.Score);
        Assert.Contains("1 region with projected shortfall.", oneShortfall.Factors);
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
        var criticality = SupplyRules.ScoreCriticality(source.Stock.DaysCover, 4, source.RegionalDemand);
        var proposal = SupplyRules.BuildProposal(3, "plan", new
        {
            sourceHash = source.Hash, Forecast = forecast, Criticality = criticality, Candidates = candidates, Allocation = allocation
        });
        var item = new SupplyCase("case", "case", source.Product, "normal-shortage", "approved", 4, Now, Now,
            source.Stock, [], forecast, criticality, candidates, allocation, null, proposal,
            new ApprovalInfo("approved", "allowed", Now, "yes"), null, source.Evidence, [], new MetricsInfo(0, 0, 0, 0, 0), null);
        var oldFormat = JsonSerializer.Deserialize<LegacyProposal>(JsonSerializer.Serialize(proposal));
        Assert.Equal(DateTimeOffset.MaxValue, oldFormat!.ExpiresAt);
        Assert.True(SupplyRules.CanExecute(item, 4, proposal.Hash, Now.AddMinutes(1)));
        Assert.False(SupplyRules.CanExecute(item with { Evidence = [source.Evidence[0] with { Hash = "changed" }, source.Evidence[1]] },
            4, proposal.Hash, Now.AddMinutes(1)));
        Assert.False(SupplyRules.CanExecute(item, 4, "tampered", Now.AddMinutes(1)));
        Assert.True(SupplyRules.CanExecute(item with { Proposal = proposal with { ExpiresAt = Now } },
            4, proposal.Hash, Now.AddMinutes(1)));
        Assert.True(SupplyRules.CanExecute(item, 4, proposal.Hash, Now.AddDays(60)));
        Assert.False(SupplyRules.CanExecute(item with { Stock = item.Stock with { ObservedAt = Now.AddMinutes(10) } },
            4, proposal.Hash, Now.AddMinutes(1)));
        Assert.False(SupplyRules.CanExecute(item with { Approval = item.Approval! with { RequiresReassessment = true } },
            4, proposal.Hash, Now.AddMinutes(1)));
        Assert.False(SupplyRules.CanExecute(item, 3, proposal.Hash, Now.AddMinutes(1)));
        Assert.False(SupplyRules.CanExecute(item with { Receipt = new ReceiptInfo("old", Now, true) },
            4, proposal.Hash, Now.AddMinutes(1)));
    }

    [Fact]
    public void ReopeningAnExpiredCasePreservesItsHistoryAndRequiresReassessment()
    {
        var source = SyntheticSourceGenerator.Create("normal-shortage", Now);
        var proposal = new ProposalInfo(6, "hash", Now, "plan");
        var oldActivity = new[] { new ActivityInfo(Now, "Workflow", "expired", "Approval deadline elapsed.") };
        var item = new SupplyCase("case", "case", source.Product, source.Scenario, "expired", 7,
            Now, Now, source.Stock, [], null, null, [], [], null, proposal,
            new ApprovalInfo("expired", null, Now, "Approval window expired."), null, source.Evidence, oldActivity,
            new MetricsInfo(0, 0, 0, 0, 0), null);

        var reopened = SupplyRules.ReopenExpiredForReview(item, Now.AddMinutes(1), "reviewer");
        Assert.Equal("awaitingApproval", reopened.Status);
        Assert.Equal(8, reopened.Version);
        Assert.Equal("pending", reopened.Approval!.Status);
        Assert.True(reopened.Approval.RequiresReassessment);
        Assert.Equal(proposal.ExpiresAt, reopened.Proposal!.ExpiresAt);
        Assert.True(reopened.Proposal.ExpiresAt <= Now.AddMinutes(1));
        Assert.Equal(proposal.Hash, reopened.Proposal.Hash);
        Assert.Equal(oldActivity[0], reopened.Activity[0]);
        Assert.Contains(Now.ToString("O"), reopened.Activity[^1].Message);
        Assert.Equal("reviewer", reopened.Activity[^1].Specialist);
        Assert.True(SupplyRules.CanStartInvestigation(reopened));
        Assert.False(SupplyRules.CanStartInvestigation(reopened with
            { Approval = reopened.Approval with { RequiresReassessment = false } }));
        Assert.False(SupplyRules.CanStartInvestigation(reopened with { Proposal = null }));
        Assert.False(SupplyRules.CanStartInvestigation(reopened with { Receipt = new ReceiptInfo("receipt", Now, true) }));
        Assert.Throws<InvalidOperationException>(() => SupplyRules.ReopenExpiredForReview(reopened, Now, "reviewer"));
        Assert.Throws<InvalidOperationException>(() => SupplyRules.ReopenExpiredForReview(
            item with { Receipt = new ReceiptInfo("receipt", Now, true) }, Now, "reviewer"));
        Assert.Throws<InvalidOperationException>(() => SupplyRules.ReopenExpiredForReview(
            item with { Proposal = proposal with { ExpiresAt = Now.AddMinutes(1) } }, Now, "reviewer"));
    }

    [Fact]
    public void SyntheticEvidenceRemainsUsableAndSupplierAgeIsMeasuredAtSnapshot()
    {
        var source = SyntheticSourceGenerator.Create("normal-shortage", Now);
        var later = Now.AddYears(2);
        Assert.True(SupplyRules.StockEvidenceIsUsable(source.Scenario, source.Stock.ObservedAt, later));
        var candidates = SupplyRules.AssessCandidates(source.Product, source.Suppliers,
            SupplyRules.EvidenceTime(source.Scenario, source.Stock.ObservedAt, later), TimeSpan.FromHours(24));
        Assert.Contains(candidates, candidate => candidate.Eligible);
        var stale = SyntheticSourceGenerator.Create("stale-supplier", Now);
        Assert.DoesNotContain(SupplyRules.AssessCandidates(stale.Product, stale.Suppliers,
            SupplyRules.EvidenceTime(stale.Scenario, stale.Stock.ObservedAt, later), TimeSpan.FromHours(24)),
            candidate => candidate.Eligible);
    }

    private sealed record LegacyProposal(int Version, string Hash, DateTimeOffset ExpiresAt, string Summary);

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
            [new AllocationInfo("North", 10, 200)], new CommunicationInfo("English", "Norwegian"), "summary", [],
            ReplaySpecialists());
        Assert.Throws<InvalidDataException>(() => SupplyRules.ValidateOutput(output, source));
    }

    [Fact]
    public void LegacyOutputMayOmitSpecialistsButStillRequiresValidEvidence()
    {
        var source = SyntheticSourceGenerator.Create("normal-shortage", DateTimeOffset.UtcNow);
        var candidates = SupplyRules.AssessCandidates(source.Product, source.Suppliers,
            DateTimeOffset.UtcNow, TimeSpan.FromHours(24));
        var output = new AgentOutput(SupplyRules.ProjectForecast(source),
            SupplyRules.ScoreCriticality(source.Stock.DaysCover, 4, source.RegionalDemand),
            candidates, SupplyRules.Allocate(source.RegionalDemand.Select(x => (x.Region, x.Demand)).ToArray(),
                candidates.Where(x => x.Eligible).Sum(x => x.AvailableUnits)),
            new CommunicationInfo(source.Product.Name, source.Product.Name), "Legacy analysis", []);

        SupplyRules.ValidateLegacyOutput(output, source);
        Assert.Throws<InvalidDataException>(() => SupplyRules.ValidateOutput(output, source));
        Assert.Throws<InvalidDataException>(() =>
            SupplyRules.ValidateLegacyOutput(output with { Candidates = [] }, source));
        Assert.Throws<InvalidDataException>(() =>
            SupplyRules.ValidateLegacyOutput(output with { Specialists = [] }, source));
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
            SupplyRules.ScoreCriticality(source.Stock.DaysCover, 4, source.RegionalDemand),
            candidates, SupplyRules.Allocate(source.RegionalDemand.Select(x => (x.Region, x.Demand)).ToArray(),
                candidates.Where(x => x.Eligible).Sum(x => x.AvailableUnits)),
            new CommunicationInfo(draft, draft), "Synthetic analysis", [], ReplaySpecialists());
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

    private static SpecialistInfo[] ReplaySpecialists() =>
    [
        new("Prediction", "completed", "Rule-based replay.", "Replay · rule-based"),
        new("Criticality", "completed", "Rule-based replay.", "Replay · rule-based"),
        new("Sourcing", "completed", "Rule-based replay.", "Replay · rule-based"),
        new("Allocation", "completed", "Rule-based replay.", "Replay · rule-based"),
        new("Communication", "completed", "Rule-based replay.", "Replay · rule-based")
    ];
}
