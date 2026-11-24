using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SupplyGuard.Core;

public sealed record ScenarioParameters(string RunId, string Name, string Preset, string[] MedicineIds,
    string BaselineReleaseId, string BaselineSha256, int StartDay, int DurationDays,
    int DemandIncreasePercent, int ReceiptReductionPercent, string Recovery, bool ComputeConsent)
{
    public string? Validate(IReadOnlyCollection<string> medicines)
    {
        if (!Regex.IsMatch(RunId ?? "", "^[a-f0-9]{32}$")) return "A valid run ID is required.";
        if (string.IsNullOrWhiteSpace(Name) || Name.Length > 80) return "Name the scenario using at most 80 characters.";
        if (Preset is not ("pandemic" or "cyber-outage")) return "Choose a supported scenario preset.";
        if (MedicineIds is null || MedicineIds.Length is < 1 or > 50 ||
            MedicineIds.Distinct(StringComparer.Ordinal).Count() != MedicineIds.Length ||
            MedicineIds.Any(id => !medicines.Contains(id))) return "Choose known medicines exactly once.";
        if (StartDay is < 1 or > 182 || DurationDays is < 1 or > 90 || StartDay + DurationDays - 1 > 182)
            return "The event must fit within the 182-day outlook, with a duration of 1-90 days.";
        if (DemandIncreasePercent is < 0 or > 300 || ReceiptReductionPercent is < 0 or > 100)
            return "Demand uplift must be 0-300%; receipt reduction must be 0-100%.";
        if (Recovery is not ("lost" or "catch-up")) return "Choose a delivery recovery assumption.";
        if (!Regex.IsMatch(BaselineReleaseId ?? "", "^sg-[a-f0-9]{24}$") ||
            !Regex.IsMatch(BaselineSha256 ?? "", "^[a-f0-9]{64}$")) return "A verified baseline ID and hash are required.";
        return ComputeConsent ? null : "Explicit confirmation of paid Fabric compute is required.";
    }

    public string Fingerprint() => Convert.ToHexString(SHA256.HashData(
        JsonSerializer.SerializeToUtf8Bytes(this, ScenarioRun.Json))).ToLowerInvariant();
}

public sealed record ScenarioRun(string Id, string Owner, ScenarioParameters Parameters,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, DateTimeOffset Deadline, DateTimeOffset BaselineObservedAt,
    string Status = "queued", string? JobId = null, bool OwnsCapacity = false,
    bool CancelRequested = false, string? Error = null, string? Outcome = null,
    string? ResultSha256 = null, DateTimeOffset? NextPollAt = null, string? WorkflowBackend = null)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    public bool Terminal => Status is "completed" or "failed" or "cancelled";
}

public sealed record ScenarioMedicineResult(string MedicineId, string Name, bool Selected,
    int? BaselineFirstShortfallDay, int? ScenarioFirstShortfallDay,
    int BaselineDeficitDays, int ScenarioDeficitDays, double BaselinePeakUnmetUnits,
    double ScenarioPeakUnmetUnits, double AdditionalEndUnmetUnits, double PendingCatchUpUnits,
    double[] BaselineBalances, double[] ScenarioBalances);

public sealed record ScenarioResult(int SchemaVersion, string SourceKind, string EngineVersion,
    string RunId, string BaselineReleaseId, string BaselineSha256, DateTimeOffset ObservedAt,
    ScenarioParameters Assumptions, int HorizonDays, ScenarioMedicineResult[] Medicines,
    string[] Limitations)
{
    public void Validate(ScenarioRun run)
    {
        if (SchemaVersion != 1 || SourceKind != "fabric-what-if" || EngineVersion != "1.0.0" ||
            RunId != run.Id || BaselineReleaseId != run.Parameters.BaselineReleaseId ||
            BaselineSha256 != run.Parameters.BaselineSha256 || HorizonDays != 182 ||
            ObservedAt != run.BaselineObservedAt || Assumptions is null ||
            Assumptions.Fingerprint() != run.Parameters.Fingerprint() ||
            Medicines is null || Medicines.Length is < 1 or > 50 ||
            Medicines.Select(m => m.MedicineId).Distinct().Count() != Medicines.Length ||
            run.Parameters.MedicineIds.Any(id => !Medicines.Any(m => m.MedicineId == id && m.Selected)) ||
            Medicines.Any(m => m.Selected != run.Parameters.MedicineIds.Contains(m.MedicineId) ||
                m.BaselineBalances is not { Length: 183 } || m.ScenarioBalances is not { Length: 183 } ||
                m.BaselineBalances.Any(v => !double.IsFinite(v)) || m.ScenarioBalances.Any(v => !double.IsFinite(v)) ||
                !double.IsFinite(m.ScenarioPeakUnmetUnits) || !double.IsFinite(m.BaselinePeakUnmetUnits) ||
                !double.IsFinite(m.AdditionalEndUnmetUnits) || !double.IsFinite(m.PendingCatchUpUnits) ||
                (!m.Selected && !m.BaselineBalances.SequenceEqual(m.ScenarioBalances))) ||
            Limitations is not { Length: > 0 })
            throw new InvalidDataException("Scenario output failed its identity, assumptions or shape checks.");
    }
}

public interface IScenarioCompute
{
    Task<string> CapacityStateAsync(CancellationToken ct);
    Task ResumeAsync(CancellationToken ct);
    Task PauseAsync(CancellationToken ct);
    Task<bool> HasActiveJobsAsync(string? exceptJob, CancellationToken ct);
    Task<ScenarioSubmission> SubmitAsync(ScenarioRun run, CancellationToken ct);
    Task<string> JobStateAsync(string jobId, CancellationToken ct);
    Task CancelAsync(string jobId, CancellationToken ct);
    Task<string> VerifyResultAsync(ScenarioRun run, CancellationToken ct);
}
public sealed record ScenarioSubmission(string JobId, int RetryAfterSeconds);

public static class ScenarioLifecycle
{
    public static bool ExecutionAuthorised(bool standingF2Only, string? verifiedUntil, DateTimeOffset now) =>
        standingF2Only || DateTimeOffset.TryParse(verifiedUntil, out var until) &&
        until > now && until <= now.AddHours(24);

    public static Task<ScenarioRun> AdvanceAsync(ScenarioRun run, IScenarioCompute compute,
        Func<ScenarioRun, Task> save, DateTimeOffset now, CancellationToken ct) =>
        AdvanceAsync(run, compute, save, now, ct, allowActiveCapacity: false);

    public static async Task<ScenarioRun> AdvanceAsync(ScenarioRun run, IScenarioCompute compute,
        Func<ScenarioRun, Task> save, DateTimeOffset now, CancellationToken ct, bool allowActiveCapacity)
    {
        if (run.Terminal) return run;
        var cancel = run.CancelRequested || now >= run.Deadline;
        run = run with { UpdatedAt = now, CancelRequested = cancel };
        if (run.Status == "queued")
        {
            if (cancel) return await Persist(run with { Status = "cancelled" });
            var capacity = await compute.CapacityStateAsync(ct);
            if (capacity != "Paused" && !(allowActiveCapacity && capacity == "Active")) return run;
            if (await compute.HasActiveJobsAsync(null, ct))
                return await Persist(run with { Error = "Capacity has other active jobs. Waiting without claiming ownership." });
            run = await Persist(run with { OwnsCapacity = capacity == "Paused", Status = "resuming", Error = null });
        }
        if (run.Status == "resuming")
        {
            var state = await compute.CapacityStateAsync(ct);
            if (cancel && state == "Paused") return await Persist(run with { Status = "finalizing", Outcome = "cancelled" });
            if (state == "Paused") { await compute.ResumeAsync(ct); return run; }
            if (state != "Active") return run;
            if (cancel) return await Persist(run with { Status = "finalizing", Outcome = "cancelled" });
            // Persist intent before the external submission. An uncertain reply must never auto-resubmit.
            run = await Persist(run with { Status = "submitting" });
            var job = await compute.SubmitAsync(run, ct);
            return await Persist(run with { Status = "running", JobId = job.JobId,
                NextPollAt = now.AddSeconds(Math.Max(0, job.RetryAfterSeconds)) });
        }
        if (run.Status == "submitting")
            return await Persist(run with { Status = "cleanupRequired",
                Error = "Notebook submission outcome is uncertain. An operator must reconcile the job; no duplicate is submitted." });
        if (run.Status is "running" or "cancelling")
        {
            if (run.NextPollAt > now) return run;
            var state = await compute.JobStateAsync(run.JobId ?? throw new InvalidDataException("Run has no job ID."), ct);
            if (state is "NotStarted" or "InProgress")
            {
                if (cancel && run.Status != "cancelling")
                {
                    await compute.CancelAsync(run.JobId!, ct);
                    return await Persist(run with { Status = "cancelling" });
                }
                return run;
            }
            if (state is not ("Completed" or "Failed" or "Cancelled" or "Canceled" or "Deduped"))
                throw new InvalidDataException("Fabric returned an unknown notebook status.");
            var outcome = state == "Completed" && !cancel ? "completed" : cancel ? "cancelled" : "failed";
            run = await Persist(run with { Status = "finalizing", Outcome = outcome,
                Error = outcome == "failed" ? $"Fabric job ended with status {state}." : null });
        }
        if (run.Status == "finalizing")
        {
            if (run.Outcome == "completed" && run.ResultSha256 is null)
                run = await Persist(run with { ResultSha256 = await compute.VerifyResultAsync(run, ct) });
            if (run.OwnsCapacity)
            {
                var capacity = await compute.CapacityStateAsync(ct);
                if (capacity is not ("Paused" or "Active")) return run;
                if (capacity == "Active")
                {
                    if (await compute.HasActiveJobsAsync(null, ct))
                        return await Persist(run with { Error = "Waiting to pause: other notebook jobs are active. Capacity is still billable." });
                    await compute.PauseAsync(ct);
                    return run;
                }
            }
            return await Persist(run with { Status = run.Outcome ?? "failed", OwnsCapacity = false });
        }
        return run;

        async Task<ScenarioRun> Persist(ScenarioRun value) { await save(value); return value; }
    }
}
