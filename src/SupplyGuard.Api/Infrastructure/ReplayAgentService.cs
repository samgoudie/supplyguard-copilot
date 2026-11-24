using SupplyGuard.Core;

namespace SupplyGuard.Api.Infrastructure;

public sealed class ReplayAgentService : IAgentService
{
    public Task<bool> IsReadyAsync(CancellationToken ct) => Task.FromResult(true);

    public Task<(AgentOutput Output, MetricsInfo Metrics)> RunAsync(SourceRelease source, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var now = DateTimeOffset.UtcNow;
        var candidates = SupplyRules.AssessCandidates(source.Product, source.Suppliers,
            SupplyRules.EvidenceTime(source.Scenario, source.Stock.ObservedAt, now), TimeSpan.FromHours(24));
        var eligible = candidates.Where(c => c.Eligible).OrderBy(c => c.LeadDays).ToArray();
        var allocation = SupplyRules.Allocate(source.RegionalDemand.Select(x => (x.Region, x.Demand)).ToArray(),
            eligible.Sum(c => c.AvailableUnits));
        var criticality = SupplyRules.ScoreCriticality(source.Stock.DaysCover, 4, source.RegionalDemand.Count);
        var candidateNames = eligible.Length == 0 ? "none" : string.Join(", ", eligible.Select(c => c.Supplier));
        var firstGap = source.Outlook?.Forecast.FirstOrDefault(w => w.NetStock <= 0);
        var prediction = source.Outlook is null ? "This case has no published weekly forecast." :
            firstGap is null ? $"No supply gap is projected in the {source.Outlook.Forecast.Count}-week baseline. Planned deliveries are assumed." :
            $"Stock is projected to run out by the week ending {firstGap.WeekEnding:dd MMM yyyy}. Planned deliveries are assumed.";
        var output = new AgentOutput(SupplyRules.ProjectForecast(source),
            criticality, candidates, allocation,
            new CommunicationInfo(
                $"Synthetic training scenario: {source.Product.Name} has {source.Stock.DaysCover} days of stock cover. Eligible synthetic suppliers: {candidateNames}. Allocation remains subject to authorised review.",
                $"Syntetisk opplæringsscenario: {source.Product.Name} har {source.Stock.DaysCover} dagers lagerdekning. Kildesnapshoten viser følgende kvalifiserte leverandører: {candidateNames}. Fordelingen må godkjennes før eventuell gjennomføring."),
            $"Replay analysis found {eligible.Length} eligible supplier(s); evidence release {source.ReleaseId} is synthetic.",
            [], [
                new SpecialistInfo("Prediction", "completed", prediction, "Replay · rule-based"),
                new SpecialistInfo("Criticality", "completed", $"Operational priority: {criticality.Level}; {source.Stock.DaysCover} days of stock cover at the snapshot. Not a clinical assessment.", "Replay · rule-based"),
                new SpecialistInfo("Sourcing", "completed", $"Rule-based compatibility and freshness checks found {eligible.Length} eligible synthetic supplier(s); no model tool selection.", "Replay · rule-based"),
                new SpecialistInfo("Allocation", "completed", $"The illustrative plan allocates {allocation.Sum(a => a.Allocated)} of {allocation.Sum(a => a.Demand)} requested units across {allocation.Count} regions. No stock is dispatched.", "Replay · rule-based"),
                new SpecialistInfo("Communication", "completed", "Template-generated bilingual drafts; no model inference.", "Replay · rule-based")
            ]);
        SupplyRules.ValidateOutput(output, source);
        return Task.FromResult((output, new MetricsInfo(0, 0, 1, 0, 0)));
    }
}
