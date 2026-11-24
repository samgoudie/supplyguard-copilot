using SupplyGuard.Core;

namespace SupplyGuard.Api.Infrastructure;

public sealed class CaseInvestigator(ICaseStore store)
{
    public async Task<SupplyCase> CompleteAsync(string id, int expectedVersion, SourceRelease source,
        AgentOutput output, MetricsInfo metrics, CancellationToken ct, bool legacyCompletion = false)
    {
        if (legacyCompletion) SupplyRules.ValidateLegacyOutput(output, source);
        else SupplyRules.ValidateOutput(output, source);
        var mandatoryReviewReason = SupplyRules.PriceShockReviewReason(source);
        var item = await store.GetAsync(id, ct) ?? throw new KeyNotFoundException("Shortage case not found.");
        if (item.Version != expectedVersion || item.Status != "investigating" ||
            item.Evidence.Count == 0 || item.Evidence[0].Hash != source.Hash)
            throw new InvalidOperationException("Investigation result is stale; case or source changed.");
        var canPropose = output.Candidates.Any(c => c.Eligible);
        var proposalVersion = item.Version + 1;
        var now = DateTimeOffset.UtcNow;
        var aiHandled = canPropose && mandatoryReviewReason is null &&
            SupplyRules.CanAutomaticallyHandle(source, output, metrics, now);
        var proposalSummary = aiHandled ? output.Summary : mandatoryReviewReason ??
            (output.Criticality.Level == "critical"
                ? "Human review required: the case has critical priority."
                : output.Forecast.DaysUntilStockout is <= 56
                    ? $"Human review required: a shortfall is projected within 56 days ({output.Forecast.DaysUntilStockout} days)."
                    : !SupplyRules.StockEvidenceIsUsable(source.Scenario, source.Stock.ObservedAt, now)
                        ? "Human review required: the stock evidence has an invalid future timestamp."
                        : output.Summary.StartsWith("Human review required:", StringComparison.OrdinalIgnoreCase)
                            ? output.Summary
                            : "Human review required: the investigation does not have the recorded AI evidence needed for automatic handling.");
        var proposal = canPropose ? SupplyRules.BuildProposal(proposalVersion, proposalSummary,
            new { sourceHash = source.Hash, output.Forecast, output.Criticality, output.Candidates, output.Allocation })
            : null;
        var specialists = output.Specialists ?? new[]
        {
            new SpecialistInfo("Prediction", "notReported", "Per-specialist activity was not recorded by the legacy workflow.", "Not recorded"),
            new SpecialistInfo("Criticality", "notReported", "Per-specialist activity was not recorded by the legacy workflow.", "Not recorded"),
            new SpecialistInfo("Sourcing", "notReported", "Per-specialist activity was not recorded by the legacy workflow.", "Not recorded"),
            new SpecialistInfo("Allocation", "notReported", "Per-specialist activity was not recorded by the legacy workflow.", "Not recorded"),
            new SpecialistInfo("Communication", "notReported", "Per-specialist activity was not recorded by the legacy workflow.", "Not recorded")
        };
        var activity = item.Activity.ToList();
        activity.Add(new ActivityInfo(now, "Workflow", "completed",
            $"Run completed: {metrics.ModelCalls} model call(s), {metrics.ToolCalls} tool call(s), {metrics.InputTokens + metrics.OutputTokens} tokens; source {source.Hash[..12]}."));
        foreach (var specialist in output.Specialists ?? [])
        {
            var observed = specialist.Metrics is { } details
                ? $" {details.ModelCalls} model call(s), {details.ToolCalls} tool call(s), {details.InputTokens + details.OutputTokens} tokens in {details.DurationMs} ms."
                : " No model or supplier-tool calls.";
            var model = specialist.Model is null ? "" : $" Model: {specialist.Model}.";
            activity.Add(new ActivityInfo(now, specialist.Name, "completed",
                $"{specialist.ExecutionMode}.{model}{observed} {specialist.Summary}"));
            activity.AddRange((specialist.ToolsUsed ?? []).Select(tool =>
                new ActivityInfo(now, specialist.Name, "tool", $"Executed {tool} against the supplied synthetic source.")));
        }
        if (output.Specialists is null)
            activity.Add(new ActivityInfo(now, "Workflow", "unrecorded",
                "The legacy workflow did not record separate specialist outputs."));
        var missingPrices = output.Candidates.Any(candidate => candidate.Quote is null);
        activity.Add(new ActivityInfo(now, "Workflow", aiHandled ? "aiHandled" : canPropose ? "reviewRequired" : "escalated",
            aiHandled
                ? $"AI investigation completed under the low-outlook policy; no recorded price was three times the usual price.{(missingPrices ? " Some supplier prices were not recorded." : "")} No stock, order, message or simulated action was made."
                : canPropose ? mandatoryReviewReason ?? "The case requires human review; no external action was taken."
                : "No eligible supplier was found; the case requires human review without a proposal."));
        var result = item with
        {
            Status = aiHandled ? "aiHandled" : canPropose ? "awaitingApproval" : "escalated", Version = proposalVersion, UpdatedAt = now,
            Specialists = specialists, Evidence = source.Evidence, Forecast = output.Forecast,
            Criticality = output.Criticality, Candidates = output.Candidates, Allocation = output.Allocation,
            Communication = output.Communication, Proposal = proposal,
            Approval = new ApprovalInfo(aiHandled ? "notRequired" : canPropose ? "pending" : "notRequested", null, null, null),
            Error = null, Metrics = metrics, Activity = activity
        };
        if (!await store.ReplaceAsync(result, item.Version, ct))
            throw new InvalidOperationException("Case changed during investigation; result was discarded.");
        return result;
    }
}
