using SupplyGuard.Api.Infrastructure;
using SupplyGuard.Core;
using Xunit;

namespace SupplyGuard.Core.Tests;

public sealed class LegacyCompletionTests
{
    [Fact]
    public async Task LegacyCompletionKeepsEvidenceButDoesNotInventSpecialistTraces()
    {
        var now = DateTimeOffset.UtcNow;
        var source = SyntheticSourceGenerator.Create("normal-shortage", now);
        var candidates = SupplyRules.AssessCandidates(source.Product, source.Suppliers, now, TimeSpan.FromHours(24));
        var output = new AgentOutput(SupplyRules.ProjectForecast(source),
            SupplyRules.ScoreCriticality(source.Stock.DaysCover, 4, source.RegionalDemand.Count),
            candidates, SupplyRules.Allocate(source.RegionalDemand.Select(x => (x.Region, x.Demand)).ToArray(),
                candidates.Where(x => x.Eligible).Sum(x => x.AvailableUnits)),
            new CommunicationInfo(source.Product.Name, source.Product.Name), "Legacy analysis", []);
        var item = new SupplyCase("case", "case", source.Product, source.Scenario, "investigating", 2,
            now, now, source.Stock, [], null, null, [], [], null, null, null, null,
            source.Evidence, [], new MetricsInfo(0, 0, 0, 0, 0), null);
        var store = new TestStore(item);
        var investigator = new CaseInvestigator(store);

        await Assert.ThrowsAsync<InvalidDataException>(() =>
            investigator.CompleteAsync(item.Id, item.Version, source, output, item.Metrics, CancellationToken.None));
        var completed = await investigator.CompleteAsync(item.Id, item.Version, source, output, item.Metrics,
            CancellationToken.None, legacyCompletion: true);

        Assert.All(completed.Specialists, specialist =>
        {
            Assert.Equal("notReported", specialist.Status);
            Assert.Equal("Not recorded", specialist.ExecutionMode);
            Assert.Null(specialist.Metrics);
        });
        Assert.Contains(completed.Activity, activity => activity.Kind == "unrecorded");
        Assert.DoesNotContain(completed.Activity, activity =>
            activity.Kind == "completed" && activity.Specialist != "Workflow");
        Assert.Equal(source.Evidence, completed.Evidence);
    }

    [Fact]
    public async Task LowOutlookWithRecordedAiAndMissingPricesIsHandledWithoutAnAction()
    {
        var (source, output, metrics, now) = LowOutlook();
        var item = Investigating(source, now);
        var completed = await new CaseInvestigator(new TestStore(item)).CompleteAsync(
            item.Id, item.Version, source, output, metrics, CancellationToken.None);

        Assert.Equal("aiHandled", completed.Status);
        Assert.Equal("notRequired", completed.Approval!.Status);
        Assert.Equal(DateTimeOffset.MaxValue, completed.Proposal!.ExpiresAt);
        Assert.Null(completed.Receipt);
        Assert.Contains(completed.Activity, activity =>
            activity.Kind == "aiHandled" && activity.Message.Contains("prices were not recorded"));
    }

    [Fact]
    public async Task MissingPriceForUnavailableSupplierIsDisclosed()
    {
        var (source, output, metrics, now) = LowOutlook(
            new SupplierQuote("GBP", 10m, 20m), secondSupplierUnavailable: true);
        var item = Investigating(source, now);
        var completed = await new CaseInvestigator(new TestStore(item)).CompleteAsync(
            item.Id, item.Version, source, output, metrics, CancellationToken.None);

        Assert.Equal("aiHandled", completed.Status);
        Assert.Contains(completed.Activity, activity =>
            activity.Kind == "aiHandled" && activity.Message.Contains("Some supplier prices were not recorded."));
    }

    [Theory]
    [InlineData(29.99, true)]
    [InlineData(30.00, false)]
    [InlineData(35.00, false)]
    public async Task RecordedThreefoldPriceIncreaseRequiresHumanReview(decimal offered, bool autoHandled)
    {
        var (source, output, metrics, now) = LowOutlook(new SupplierQuote("GBP", 10m, offered));
        var item = Investigating(source, now);
        var completed = await new CaseInvestigator(new TestStore(item)).CompleteAsync(
            item.Id, item.Version, source, output, metrics, CancellationToken.None);

        Assert.Equal(autoHandled ? "aiHandled" : "awaitingApproval", completed.Status);
        Assert.Equal(DateTimeOffset.MaxValue, completed.Proposal!.ExpiresAt);
        Assert.Null(completed.Receipt);
        if (!autoHandled)
        {
            Assert.Equal("pending", completed.Approval!.Status);
            Assert.Contains("at least three times", completed.Proposal.Summary);
        }
    }

    [Theory]
    [InlineData(56, false)]
    [InlineData(57, true)]
    public async Task AutomaticHandlingRequiresMoreThanFiftySixDaysUntilShortfall(int days, bool autoHandled)
    {
        var (source, output, metrics, now) = LowOutlook(daysCover: days);
        var item = Investigating(source, now);
        var completed = await new CaseInvestigator(new TestStore(item)).CompleteAsync(
            item.Id, item.Version, source, output, metrics, CancellationToken.None);
        Assert.Equal(autoHandled ? "aiHandled" : "awaitingApproval", completed.Status);
        if (!autoHandled) Assert.Contains("within 56 days", completed.Proposal!.Summary);
    }

    [Fact]
    public async Task NoEligibleSupplierIsEscalatedForHumanReview()
    {
        var (source, output, metrics, now) = LowOutlook(noSupply: true);
        var item = Investigating(source, now);
        var completed = await new CaseInvestigator(new TestStore(item)).CompleteAsync(
            item.Id, item.Version, source, output, metrics, CancellationToken.None);
        Assert.Equal("escalated", completed.Status);
        Assert.Null(completed.Proposal);
        Assert.Null(completed.Receipt);
        Assert.Contains(completed.Activity, activity => activity.Kind == "escalated");
    }

    [Fact]
    public async Task CriticalPriorityAndInvalidPricesRequireHumanReview()
    {
        var (criticalSource, criticalOutput, criticalMetrics, now) = LowOutlook(daysCover: 1);
        var critical = Investigating(criticalSource, now);
        var completed = await new CaseInvestigator(new TestStore(critical)).CompleteAsync(
            critical.Id, critical.Version, criticalSource, criticalOutput, criticalMetrics, CancellationToken.None);
        Assert.Equal("awaitingApproval", completed.Status);
        Assert.Contains("critical priority", completed.Proposal!.Summary);

        var (priceSource, priceOutput, priceMetrics, priceNow) = LowOutlook(new SupplierQuote("GBP", 0m, 10m));
        var invalidPrice = Investigating(priceSource, priceNow);
        completed = await new CaseInvestigator(new TestStore(invalidPrice)).CompleteAsync(
            invalidPrice.Id, invalidPrice.Version, priceSource, priceOutput, priceMetrics, CancellationToken.None);
        Assert.Equal("awaitingApproval", completed.Status);
        Assert.Contains("invalid recorded price", completed.Proposal!.Summary);
    }

    [Fact]
    public async Task ReplayIsNotReportedAsAnAiHandledInvestigation()
    {
        var (source, output, _, now) = LowOutlook();
        output = output with
        {
            ToolsUsed = [],
            Specialists = output.Specialists!.Select(specialist =>
                new SpecialistInfo(specialist.Name, "completed", specialist.Summary, "Replay · rule-based")).ToArray()
        };
        var item = Investigating(source, now);
        var completed = await new CaseInvestigator(new TestStore(item)).CompleteAsync(
            item.Id, item.Version, source, output, new MetricsInfo(0, 0, 0, 0, 0), CancellationToken.None);
        Assert.Equal("awaitingApproval", completed.Status);
        Assert.Contains("recorded AI evidence", completed.Proposal!.Summary);
        Assert.DoesNotContain(completed.Activity, activity => activity.Kind == "aiHandled");
    }

    [Fact]
    public void AutomaticHandlingRequiresLowOutlookNonCriticalPriorityAndRecordedAi()
    {
        var (source, output, metrics, now) = LowOutlook();
        Assert.True(SupplyRules.CanAutomaticallyHandle(source, output, metrics, now));
        Assert.False(SupplyRules.CanAutomaticallyHandle(source, output with
        {
            Forecast = output.Forecast with { Risk = "moderate" }
        }, metrics, now));
        Assert.False(SupplyRules.CanAutomaticallyHandle(source, output with
        {
            Criticality = output.Criticality with { Level = "critical" }
        }, metrics, now));
        Assert.False(SupplyRules.CanAutomaticallyHandle(source, output with
        {
            Candidates = output.Candidates.Select(candidate => candidate with { Eligible = false }).ToArray()
        }, metrics, now));
        Assert.False(SupplyRules.CanAutomaticallyHandle(source, output with { Specialists = null }, metrics, now));
        Assert.False(SupplyRules.CanAutomaticallyHandle(source, output, metrics with { ModelCalls = 0 }, now));
        Assert.False(SupplyRules.CanAutomaticallyHandle(source, output, metrics with { ToolCalls = 0 }, now));
        Assert.True(SupplyRules.CanAutomaticallyHandle(source, output, metrics, now.AddDays(2)));
        Assert.True(SupplyRules.CanAutomaticallyHandle(source, output with
        {
            Forecast = output.Forecast with { DaysUntilStockout = null }
        }, metrics, now));
    }

    private static SupplyCase Investigating(SourceRelease source, DateTimeOffset now) =>
        new("case", "case", source.Product, source.Scenario, "investigating", 2, now, now,
            source.Stock, [], null, null, [], [], null, null, null, null, source.Evidence, [],
            new MetricsInfo(0, 0, 0, 0, 0), null);

    private static (SourceRelease Source, AgentOutput Output, MetricsInfo Metrics, DateTimeOffset Now) LowOutlook(
        SupplierQuote? quote = null, int daysCover = 75, bool noSupply = false, bool secondSupplierUnavailable = false)
    {
        var now = DateTimeOffset.UtcNow;
        var original = SyntheticSourceGenerator.Create("normal-shortage", now);
        var evidence = original.Evidence.Select(item => item with { Hash = "" }).ToArray();
        var source = original with
        {
            Stock = original.Stock with { OnHand = daysCover * 40, DailyDemand = 40m, DaysCover = daysCover },
            Suppliers = original.Suppliers.Select((supplier, index) => supplier with
            {
                AvailableUnits = noSupply || (secondSupplierUnavailable && index == 1) ? 0 : supplier.AvailableUnits,
                Quote = index == 0 ? quote : null
            }).ToArray(),
            Evidence = evidence
        };
        var hash = SyntheticSourceGenerator.Fingerprint(source.Scenario, source.Product, source.Stock,
            source.Suppliers, source.RegionalDemand, evidence, source.Outlook);
        source = source with { Hash = hash, Evidence = evidence.Select(item => item with { Hash = hash }).ToArray() };
        var candidates = SupplyRules.AssessCandidates(source.Product, source.Suppliers, now, TimeSpan.FromHours(24));
        var forecast = SupplyRules.ProjectForecast(source);
        var criticality = SupplyRules.ScoreCriticality(source.Stock.DaysCover, 4, source.RegionalDemand.Count);
        var tools = new[] { "supplier_catalogue", "supplier_list" };
        var specialists = new[] { "Prediction", "Criticality", "Sourcing", "Allocation", "Communication" }
            .Select(name => new SpecialistInfo(name, "completed", "Recorded synthetic assessment.", "Azure OpenAI", "test-model",
                name == "Sourcing" ? tools : [], new MetricsInfo(10, 5, 1, 1, name == "Sourcing" ? 2 : 0)))
            .ToArray();
        var output = new AgentOutput(forecast, criticality, candidates,
            SupplyRules.Allocate(source.RegionalDemand.Select(item => (item.Region, item.Demand)).ToArray(),
                candidates.Where(item => item.Eligible).Sum(item => item.AvailableUnits)),
            new CommunicationInfo(source.Product.Name, source.Product.Name), "Synthetic assessment.", tools, specialists);
        return (source, output, new MetricsInfo(50, 25, 5, 5, 2), now);
    }

    private sealed class TestStore(SupplyCase item) : ICaseStore
    {
        public Task InitializeAsync(CancellationToken ct) => Task.CompletedTask;
        public Task<IReadOnlyList<SupplyCase>> ListAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<SupplyCase>>([item]);
        public Task<SupplyCase?> GetAsync(string id, CancellationToken ct) =>
            Task.FromResult<SupplyCase?>(item.Id == id ? item : null);
        public Task<WorkflowInstanceOwner?> GetWorkflowOwnerAsync(string instanceId, CancellationToken ct) =>
            Task.FromResult<WorkflowInstanceOwner?>(null);
        public Task<bool> InsertAsync(SupplyCase value, CancellationToken ct) => throw new NotSupportedException();
        public Task<bool> SupersedeAsync(string id, int version, string retainedId, int retainedVersion, string actor, CancellationToken ct) =>
            throw new NotSupportedException();
        public Task<bool> ReplaceAsync(SupplyCase value, int expectedVersion, CancellationToken ct, WorkflowSignal? signal = null)
        {
            if (item.Version != expectedVersion) return Task.FromResult(false);
            item = value;
            return Task.FromResult(true);
        }
        public Task<IReadOnlyList<WorkflowOutboxMessage>> PendingOutboxAsync(CancellationToken ct) =>
            throw new NotSupportedException();
        public Task MarkOutboxDeliveredAsync(string id, string? error, CancellationToken ct) =>
            throw new NotSupportedException();
        public Task<bool> IsReadyAsync(CancellationToken ct) => Task.FromResult(true);
    }
}
