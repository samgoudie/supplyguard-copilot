using SupplyGuard.Core;

namespace SupplyGuard.Api.Infrastructure;

public sealed class ReplayAgentService : IAgentService
{
    public Task<bool> IsReadyAsync(CancellationToken ct) => Task.FromResult(true);

    public Task<(AgentOutput Output, MetricsInfo Metrics)> RunAsync(SourceRelease source, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var now = DateTimeOffset.UtcNow;
        var candidates = SupplyRules.AssessCandidates(source.Product, source.Suppliers, now, TimeSpan.FromHours(24));
        var eligible = candidates.Where(c => c.Eligible).OrderBy(c => c.LeadDays).ToArray();
        var allocation = SupplyRules.Allocate(source.RegionalDemand.Select(x => (x.Region, x.Demand)).ToArray(),
            eligible.Sum(c => c.AvailableUnits));
        var days = (int)Math.Ceiling(source.Stock.OnHand / source.Stock.DailyDemand);
        var risk = days <= 3 ? "high" : days <= 7 ? "moderate" : "low";
        var criticality = SupplyRules.ScoreCriticality(source.Stock.DaysCover, 4, source.RegionalDemand.Count);
        var candidateNames = eligible.Length == 0 ? "none" : string.Join(", ", eligible.Select(c => c.Supplier));
        var output = new AgentOutput(new ForecastInfo(days, risk, "Deterministic inventory balance"),
            criticality, candidates, allocation,
            new CommunicationInfo(
                $"Synthetic training scenario: {source.Product.Name} has {source.Stock.DaysCover} days of stock cover. Eligible synthetic suppliers: {candidateNames}. Allocation remains subject to authorised review.",
                $"Syntetisk opplæringsscenario: {source.Product.Name} har {source.Stock.DaysCover} dagers lagerdekning. Kildesnapshoten viser følgende kvalifiserte leverandører: {candidateNames}. Fordelingen må godkjennes før eventuell gjennomføring."),
            $"Replay analysis found {eligible.Length} eligible supplier(s); evidence release {source.ReleaseId} is synthetic.",
            new[] { "supplier_catalogue", "supplier_list", "supplier_read" });
        SupplyRules.ValidateOutput(output, source);
        return Task.FromResult((output, new MetricsInfo(0, 0, 1, 0, 3)));
    }
}
