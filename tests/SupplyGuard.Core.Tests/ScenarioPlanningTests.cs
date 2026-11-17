using SupplyGuard.Core;
using Xunit;

namespace SupplyGuard.Core.Tests;

public sealed class ScenarioPlanningTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-10-27T16:00:00Z");
    private static ScenarioParameters Parameters() => new(new string('a', 32), "Logistics outage", "cyber-outage",
        ["MED-A"], "sg-" + new string('b', 24), new string('c', 64), 1, 30, 0, 100, "lost", true);
    private static ScenarioRun Run(string status = "queued", bool owns = false, string? job = null) =>
        new(Parameters().RunId, "owner", Parameters(), Now, Now, Now.AddHours(1), Now.Date,
            status, job, owns);

    [Fact]
    public void InputValidationBindsConsentLimitsAndMedicineSelection()
    {
        Assert.Null(Parameters().Validate(["MED-A"]));
        Assert.NotNull((Parameters() with { ComputeConsent = false }).Validate(["MED-A"]));
        Assert.NotNull((Parameters() with { DurationDays = 30, StartDay = 180 }).Validate(["MED-A"]));
        Assert.NotNull((Parameters() with { MedicineIds = ["MED-A", "MED-A"] }).Validate(["MED-A"]));
        Assert.NotNull((Parameters() with { MedicineIds = ["unknown"] }).Validate(["MED-A"]));
        Assert.NotNull((Parameters() with { RunId = "../latest.json" }).Validate(["MED-A"]));
        Assert.NotNull((Parameters() with { DemandIncreasePercent = 301 }).Validate(["MED-A"]));
        Assert.Equal(Parameters().Fingerprint(), Parameters().Fingerprint());
        Assert.NotEqual(Parameters().Fingerprint(), (Parameters() with { DurationDays = 31 }).Fingerprint());
    }

    [Fact]
    public async Task ExistingActiveCapacityIsNeverClaimedOrPaused()
    {
        var compute = new Compute { Capacity = "Active", ActiveJobs = true };
        var run = await Advance(Run(), compute);
        Assert.Equal("queued", run.Status);
        Assert.False(run.OwnsCapacity);
        Assert.Equal(0, compute.Resumes + compute.Pauses + compute.Submissions);
    }

    [Fact]
    public void StandingCostPolicyMustBeExplicitAndDoesNotRestampExpiredAttestation()
    {
        Assert.False(ScenarioLifecycle.ExecutionAuthorised(false, null, Now));
        Assert.False(ScenarioLifecycle.ExecutionAuthorised(false, Now.AddSeconds(-1).ToString("O"), Now));
        Assert.False(ScenarioLifecycle.ExecutionAuthorised(false, Now.AddHours(25).ToString("O"), Now));
        Assert.True(ScenarioLifecycle.ExecutionAuthorised(false, Now.AddHours(12).ToString("O"), Now));
        Assert.True(ScenarioLifecycle.ExecutionAuthorised(true, null, Now));
        Assert.True(ScenarioLifecycle.ExecutionAuthorised(true, "expired or invalid", Now));
    }

    [Fact]
    public async Task StandingPolicyCanBorrowIdleActiveCapacityWithoutPausingChat()
    {
        var compute = new Compute { Capacity = "Active" };
        Task<ScenarioRun> Borrow(ScenarioRun value) => ScenarioLifecycle.AdvanceAsync(
            value, compute, _ => Task.CompletedTask, Now, CancellationToken.None, allowActiveCapacity: true);
        var run = await Borrow(Run());
        Assert.Equal("running", run.Status);
        Assert.False(run.OwnsCapacity);
        Assert.Equal(1, compute.Submissions);
        compute.Job = "Completed";
        run = await Borrow(run);
        Assert.Equal("completed", run.Status);
        Assert.NotNull(run.ResultSha256);
        Assert.Equal("Active", compute.Capacity);
        Assert.Equal(0, compute.Resumes + compute.Pauses);
    }

    [Fact]
    public async Task StandingPolicyStillWaitsForOtherJobsAndCleansUpOnlyOwnedCapacity()
    {
        var compute = new Compute { Capacity = "Active", ActiveJobs = true };
        var run = await ScenarioLifecycle.AdvanceAsync(Run(), compute, _ => Task.CompletedTask,
            Now, CancellationToken.None, allowActiveCapacity: true);
        Assert.Equal("queued", run.Status);
        Assert.Equal(0, compute.Submissions + compute.Pauses);
        compute.ActiveJobs = false;
        compute.Capacity = "Paused";
        run = await ScenarioLifecycle.AdvanceAsync(run, compute, _ => Task.CompletedTask,
            Now, CancellationToken.None, allowActiveCapacity: true);
        Assert.True(run.OwnsCapacity);
        Assert.Equal(1, compute.Resumes);
    }

    [Fact]
    public async Task PaidSubmissionStartsOnceAndCompletesOnlyAfterPause()
    {
        var compute = new Compute();
        var run = await Advance(Run(), compute);
        Assert.Equal("resuming", run.Status);
        Assert.True(run.OwnsCapacity);
        Assert.Equal(1, compute.Resumes);
        run = await Advance(run, compute);
        Assert.Equal("running", run.Status);
        Assert.Equal(1, compute.Submissions);
        run = await Advance(run, compute);
        Assert.Equal(1, compute.Submissions);
        compute.Job = "Completed";
        run = await Advance(run, compute);
        Assert.Equal("finalizing", run.Status);
        Assert.Equal(1, compute.Pauses);
        run = await Advance(run, compute);
        Assert.Equal("completed", run.Status);
        Assert.False(run.OwnsCapacity);
        Assert.NotNull(run.ResultSha256);
        await Advance(run, compute);
        Assert.Equal(1, compute.Submissions);
    }

    [Fact]
    public async Task CancellationWaitsForActualJobTerminationBeforePausing()
    {
        var compute = new Compute { Capacity = "Active" };
        var run = await Advance(Run("running", true, "job") with { CancelRequested = true }, compute);
        Assert.Equal("cancelling", run.Status);
        Assert.Equal(1, compute.Cancels);
        Assert.Equal(0, compute.Pauses);
        run = await Advance(run, compute);
        Assert.Equal(1, compute.Cancels);
        compute.Job = "Cancelled";
        run = await Advance(run, compute);
        run = await Advance(run, compute);
        Assert.Equal("cancelled", run.Status);
        Assert.Equal(1, compute.Pauses);
    }

    [Fact]
    public async Task QueuedCancellationAndExpiredConsentNeverResumeCapacity()
    {
        var compute = new Compute();
        Assert.Equal("cancelled", (await Advance(Run() with { CancelRequested = true }, compute)).Status);
        var run = await Advance(Run("resuming", true) with { CancelRequested = true }, compute);
        Assert.Equal("finalizing", run.Status);
        Assert.Equal(0, compute.Resumes);
    }

    [Fact]
    public async Task OldSyntheticBaselineCanBeSubmittedWithinTheConsentedRunDeadline()
    {
        var compute = new Compute { Capacity = "Active" };
        var run = await Advance(Run("resuming", true) with { BaselineObservedAt = Now.AddYears(-1) }, compute);
        Assert.Equal("running", run.Status);
        Assert.Equal(1, compute.Submissions);
        var expired = await Advance(Run("resuming", true) with
        {
            BaselineObservedAt = Now.AddYears(-1), Deadline = Now.AddSeconds(-1)
        }, compute);
        Assert.Equal("cancelled", expired.Outcome);
        Assert.Equal(1, compute.Submissions);
    }

    [Fact]
    public async Task UncertainSubmissionDoesNotLaunchADuplicateOrStopUnrelatedWork()
    {
        var compute = new Compute { Capacity = "Active" };
        var run = await Advance(Run("submitting", true), compute);
        Assert.Equal("cleanupRequired", run.Status);
        Assert.Equal(0, compute.Submissions + compute.Pauses);
    }

    [Fact]
    public async Task CleanupDefersWhenAnotherNotebookIsActive()
    {
        var compute = new Compute { Capacity = "Active", ActiveJobs = true };
        var run = await Advance(Run("finalizing", true) with { Outcome = "failed" }, compute);
        Assert.Equal("finalizing", run.Status);
        Assert.True(run.OwnsCapacity);
        Assert.Contains("billable", run.Error);
        Assert.Equal(0, compute.Pauses);
    }

    [Fact]
    public async Task FailedJobStillCleansUpOwnedCapacity()
    {
        var compute = new Compute { Capacity = "Active", Job = "Failed" };
        var run = await Advance(Run("running", true, "job"), compute);
        Assert.Equal("finalizing", run.Status);
        run = await Advance(run, compute);
        Assert.Equal("failed", run.Status);
        Assert.Equal(1, compute.Pauses);
    }

    [Fact]
    public async Task OldSyntheticBaselineDoesNotExpireWhileQueued()
    {
        var compute = new Compute();
        var run = await Advance(Run() with { BaselineObservedAt = Now.AddYears(-1) }, compute);
        Assert.Equal("resuming", run.Status);
        Assert.Equal(1, compute.Resumes);
        Assert.Equal(0, compute.Submissions);
    }

    [Fact]
    public async Task PausedCleanupDoesNotNeedUnavailableFabricJobReads()
    {
        var compute = new Compute { ActiveJobs = true };
        var run = await Advance(Run("finalizing", true) with { Outcome = "cancelled" }, compute);
        Assert.Equal("cancelled", run.Status);
        Assert.Equal(0, compute.Pauses);
    }

    [Fact]
    public async Task InitialRetryAfterIsHonouredBeforeJobPolling()
    {
        var compute = new Compute { Capacity = "Active", Job = "Completed" };
        var run = await Advance(Run("running", true, "job") with { NextPollAt = Now.AddMinutes(1) }, compute);
        Assert.Equal("running", run.Status);
        Assert.Equal(0, compute.Pauses);
    }

    [Fact]
    public void StoredResultsMustMatchThePinnedRunAndLeaveControlsUnchanged()
    {
        var run = Run();
        ScenarioMedicineResult Medicine(string id, bool selected) => new(id, id, selected,
            null, null, 0, 0, 0, 0, 0, 0, new double[183], new double[183]);
        var result = new ScenarioResult(1, "fabric-what-if", "1.0.0", run.Id,
            run.Parameters.BaselineReleaseId, run.Parameters.BaselineSha256,
            run.BaselineObservedAt, run.Parameters, 182,
            [Medicine("MED-A", true), Medicine("MED-B", false)], ["test fixture"]);
        result.Validate(run);
        Assert.Throws<InvalidDataException>(() => (result with { BaselineSha256 = new string('d', 64) }).Validate(run));
        Assert.Throws<InvalidDataException>(() => (result with { Assumptions = run.Parameters with { DurationDays = 31 } }).Validate(run));
        result.Medicines[1].ScenarioBalances[10] = 100;
        Assert.Throws<InvalidDataException>(() => result.Validate(run));
        result.Medicines[1].ScenarioBalances[10] = double.NaN;
        Assert.Throws<InvalidDataException>(() => result.Validate(run));
    }

    private static Task<ScenarioRun> Advance(ScenarioRun run, Compute compute) =>
        ScenarioLifecycle.AdvanceAsync(run, compute, _ => Task.CompletedTask, Now, CancellationToken.None);

    private sealed class Compute : IScenarioCompute
    {
        public string Capacity = "Paused", Job = "InProgress";
        public bool ActiveJobs;
        public int Resumes, Pauses, Submissions, Cancels;
        public Task<string> CapacityStateAsync(CancellationToken ct) => Task.FromResult(Capacity);
        public Task ResumeAsync(CancellationToken ct) { Resumes++; Capacity = "Active"; return Task.CompletedTask; }
        public Task PauseAsync(CancellationToken ct) { Pauses++; Capacity = "Paused"; return Task.CompletedTask; }
        public Task<bool> HasActiveJobsAsync(string? except, CancellationToken ct) => Task.FromResult(ActiveJobs);
        public Task<ScenarioSubmission> SubmitAsync(ScenarioRun run, CancellationToken ct) { Submissions++; return Task.FromResult(new ScenarioSubmission("job", 0)); }
        public Task<string> JobStateAsync(string job, CancellationToken ct) => Task.FromResult(Job);
        public Task CancelAsync(string job, CancellationToken ct) { Cancels++; return Task.CompletedTask; }
        public Task<string> VerifyResultAsync(ScenarioRun run, CancellationToken ct) => Task.FromResult(new string('f', 64));
    }
}
