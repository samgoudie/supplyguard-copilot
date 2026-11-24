using System.Text.Json.Serialization;

namespace SupplyGuard.Core;

public sealed record WorkspaceResponse(UserInfo User, RuntimeInfo Runtime, IReadOnlyList<SupplyCase> Cases,
    IReadOnlyList<MedicineAvailabilityInfo> Medicines, IReadOnlyList<ScenarioInfo> Scenarios, IReadOnlyList<ReadinessItem> Readiness,
    DataSourceInfo? DataSource = null, bool ReadOnly = false);
public sealed record UserInfo(string Name, string Email);
public sealed record RuntimeInfo(string Profile, string Model, string Deployment, string ModelVersion, string Geography, string Workflow);
public sealed record ScenarioInfo(string Id, string Name, string Description);
public sealed record ReadinessItem(string Name, string Status, string Detail);
public sealed record ProductInfo(string Code, string Name, string Strength, string Formulation, string Route);
public sealed record StockInfo(int OnHand, decimal DailyDemand, int DaysCover, DateTimeOffset ObservedAt);
public sealed record MedicineAvailabilityInfo(string Id, ProductInfo Product, StockInfo Stock, SupplyOutlook Outlook,
    SupplyPlanningInfo? Planning = null);
public sealed record SupplySignalInfo(string Id, string Kind, string Summary, DateTimeOffset KnownAt,
    DateTimeOffset EffectiveFrom, DateTimeOffset EffectiveUntil, decimal ReceiptFactor, decimal DemandMultiplier);
public sealed record SupplyReceiptInfo(string Id, DateTimeOffset ExpectedAt, int Units, string Status, DateTimeOffset KnownAt);
public sealed record SupplyPlanningInfo(IReadOnlyList<SupplySignalInfo> Signals, IReadOnlyList<SupplyReceiptInfo> Receipts,
    int MitigationLeadDays, string MitigationLeadTimeBasis);
public sealed record DemandHistoryWeek(DateTimeOffset WeekEnding, decimal Demand, int ReceivedUnits, int SupplierLeadDays);
public sealed record SupplyForecastWeek(int Week, DateTimeOffset WeekEnding, decimal Demand, decimal DemandLow,
    decimal DemandHigh, int PlannedReceipts, decimal NetStock, decimal StockLow, decimal StockHigh);
public sealed record ForecastBacktest(int HorizonWeeks, int Origins, decimal ModelWape, decimal BaselineWape);
public sealed record SupplyOutlook(string Method, DateTimeOffset AsOf, IReadOnlyList<DemandHistoryWeek> History,
    IReadOnlyList<SupplyForecastWeek> Forecast, IReadOnlyList<ForecastBacktest> Backtests,
    decimal WeeklyTrend, string Limitations);
public sealed record SpecialistInfo(string Name, string Status, string Summary, string ExecutionMode = "Not run",
    string? Model = null, IReadOnlyList<string>? ToolsUsed = null, MetricsInfo? Metrics = null);
public sealed record ForecastInfo(int? DaysUntilStockout, string Risk, string Method);
public sealed record CriticalityInfo(int Score, string Level, IReadOnlyList<string> Factors);
public sealed record SupplierQuote(string Currency, decimal UsualUnitPrice, decimal OfferedUnitPrice);
public sealed record CandidateInfo(string Id, string Supplier, string ProductCode, string Strength, string Formulation,
    string Route, int AvailableUnits, int LeadDays, DateTimeOffset ObservedAt, bool Eligible, string Reason,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    SupplierQuote? Quote = null);
public sealed record AllocationInfo(string Region, int Demand, int Allocated);
public sealed record CommunicationInfo(string English, string Norwegian);
public sealed record ProposalInfo(int Version, string Hash, DateTimeOffset ExpiresAt, string Summary);
public sealed record ApprovalInfo(string Status, string? By, DateTimeOffset? At, string? Note,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool RequiresReassessment = false);
public sealed record ReceiptInfo(string Id, DateTimeOffset At, bool Simulated);
public sealed record EvidenceInfo(string Id, string Label, string Source, string Hash, DateTimeOffset At);
public sealed record ActivityInfo(DateTimeOffset At, string Specialist, string Kind, string Message);
public sealed record MetricsInfo(int InputTokens, int OutputTokens, long DurationMs, int ModelCalls, int ToolCalls);

public sealed record SupplyCase(
    string Id, string Title, ProductInfo Product, string Scenario, string Status, int Version,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, StockInfo Stock, IReadOnlyList<SpecialistInfo> Specialists,
    ForecastInfo? Forecast, CriticalityInfo? Criticality, IReadOnlyList<CandidateInfo> Candidates,
    IReadOnlyList<AllocationInfo> Allocation, CommunicationInfo? Communication, ProposalInfo? Proposal,
    ApprovalInfo? Approval, ReceiptInfo? Receipt, IReadOnlyList<EvidenceInfo> Evidence,
    IReadOnlyList<ActivityInfo> Activity, MetricsInfo Metrics, string? Error)
{
    [JsonIgnore]
    public byte[]? RowVersionToken { get; init; }
}

public sealed record CreateCaseRequest(string Scenario, string? MedicineId = null, string? DatasetReleaseId = null);
public sealed record VersionRequest(int Version, string? DatasetReleaseId = null);
public sealed record SupersedeCaseRequest(int Version, string RetainedCaseId, int RetainedVersion);
public sealed record WorkflowExpiryRequest(int? Version);
public sealed record DecisionRequest(int Version, string ProposalHash, string Decision, string Note);
public sealed record ExecuteRequest(int Version, string ProposalHash);
public sealed record WorkflowCompletion(int Version, string SourceHash, AgentOutput Output, MetricsInfo Metrics);

public sealed record SourceRelease(string Scenario, string ReleaseId, string Hash, DateTimeOffset PublishedAt,
    ProductInfo Product, StockInfo Stock, IReadOnlyList<CandidateInfo> Suppliers, IReadOnlyList<AllocationInfo> RegionalDemand,
    IReadOnlyList<EvidenceInfo> Evidence,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] SupplyOutlook? Outlook = null);
public sealed record SourceReleaseStage(string ReleaseId, string Stage, string ValidationStatus, string SourceHash, SourceRelease Release);
public sealed record SourcePublicationArtifact(string Path, string Sha256);
public sealed record SourcePublicationManifest(string ReleaseId, string Scenario, string SourceHash,
    DateTimeOffset PublishedAt, IReadOnlyList<SourcePublicationArtifact> Artifacts, string ManifestHash);

public sealed record AgentOutput(
    ForecastInfo Forecast, CriticalityInfo Criticality, IReadOnlyList<CandidateInfo> Candidates,
    IReadOnlyList<AllocationInfo> Allocation, CommunicationInfo Communication, string Summary,
    IReadOnlyList<string> ToolsUsed, IReadOnlyList<SpecialistInfo>? Specialists = null);
