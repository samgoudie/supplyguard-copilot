using SupplyGuard.Core;

namespace SupplyGuard.Api.Infrastructure;

public sealed class CaseInvestigator(ICaseStore store, IConfiguration configuration)
{
    public async Task<SupplyCase> CompleteAsync(string id, int expectedVersion, SourceRelease source,
        AgentOutput output, MetricsInfo metrics, CancellationToken ct)
    {
        SupplyRules.ValidateOutput(output, source);
        var item = await store.GetAsync(id, ct) ?? throw new KeyNotFoundException("Shortage case not found.");
        if (item.Version != expectedVersion || item.Status != "investigating" ||
            item.Evidence.Count == 0 || item.Evidence[0].Hash != source.Hash)
            throw new InvalidOperationException("Investigation result is stale; case or source changed.");
        var canPropose = output.Candidates.Any(c => c.Eligible);
        var proposalVersion = item.Version + 1;
        var now = DateTimeOffset.UtcNow;
        var proposal = canPropose ? SupplyRules.BuildProposal(proposalVersion, output.Summary,
            new { sourceHash = source.Hash, output.Forecast, output.Criticality, output.Candidates, output.Allocation }, now, TimeSpan.FromHours(4))
            : null;
        var specialists = new[]
        {
            new SpecialistInfo("Prediction", "completed", output.Forecast.DaysUntilStockout is { } days
                ? $"Projected shortfall: {days} days; {output.Forecast.Method}."
                : $"No shortfall in the published horizon; {output.Forecast.Method}."),
            new SpecialistInfo("Criticality", "completed", $"{output.Criticality.Level} ({output.Criticality.Score}/100)."),
            new SpecialistInfo("Sourcing", "completed", $"{output.Candidates.Count(c => c.Eligible)} eligible supplier(s); source calls are bounded."),
            new SpecialistInfo("Allocation", "completed", $"{output.Allocation.Sum(a => a.Allocated)} units allocated without exceeding supply."),
            new SpecialistInfo("Communication", "completed", "English and Norwegian drafts are grounded in the synthetic source.")
        };
        var activity = item.Activity.ToList();
        activity.Add(new ActivityInfo(now, "Workflow", "model", $"Run completed using {configuration["AzureOpenAI:Deployment"] ?? "Replay v1"}; source {source.Hash[..12]}."));
        activity.AddRange(output.ToolsUsed.Select(tool => new ActivityInfo(now, "Sourcing", "tool", $"Executed {tool} against the supplied synthetic source.")));
        activity.Add(new ActivityInfo(now, "Proposal", canPropose ? "created" : "escalated",
            canPropose ? "Proposal is awaiting authorised approval; no external action was taken." : "No eligible supplier was found; case escalated without a proposal."));
        var result = item with
        {
            Status = canPropose ? "awaitingApproval" : "escalated", Version = proposalVersion, UpdatedAt = now,
            Specialists = specialists, Evidence = source.Evidence, Forecast = output.Forecast,
            Criticality = output.Criticality, Candidates = output.Candidates, Allocation = output.Allocation,
            Communication = output.Communication, Proposal = proposal,
            Approval = new ApprovalInfo(canPropose ? "pending" : "notRequested", null, null, null),
            Error = null, Metrics = metrics, Activity = activity
        };
        if (!await store.ReplaceAsync(result, item.Version, ct))
            throw new InvalidOperationException("Case changed during investigation; result was discarded.");
        return result;
    }
}
