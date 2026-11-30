using System.Security.Cryptography;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace SupplyGuard.Core;

public static class ScenarioCatalog
{
    public static readonly IReadOnlyList<ScenarioInfo> All = new[]
    {
        new ScenarioInfo("normal-shortage", "Normal shortage", "Fresh, compatible supplier stock can cover a shortfall."),
        new ScenarioInfo("stale-supplier", "Stale supplier evidence", "Supplier catalogue data is out of date and must be excluded."),
        new ScenarioInfo("incompatible-formulation", "Incompatible formulation", "Available stock is not the requested product formulation."),
        new ScenarioInfo("no-alternative", "No alternative supply", "No eligible supplier can meet the regional need.")
    };

    public static bool IsValid(string id) => id == FabricScenarioData.ScenarioId || All.Any(x => x.Id == id);
}

public static class MedicineCatalog
{
    public sealed record Entry(string Id, ProductInfo Product, int OnHand, decimal DailyDemand, int SupplierUnits);

    private static readonly DateTimeOffset SampledAt = DateTimeOffset.UtcNow.AddMinutes(-10);

    public static readonly IReadOnlyList<Entry> All =
    [
        new("MED-1042", new ProductInfo("MED-1042", "Amoxicillin", "500 mg", "capsule", "oral"), 160, 40m, 195),
        new("MED-2057", new ProductInfo("MED-2057", "Paracetamol", "500 mg", "tablet", "oral"), 360, 60m, 420),
        new("MED-3178", new ProductInfo("MED-3178", "Salbutamol", "100 micrograms/dose", "inhaler", "inhaled"), 45, 15m, 60),
        new("MED-4289", new ProductInfo("MED-4289", "Metformin", "500 mg", "tablet", "oral"), 560, 80m, 300),
        new("MED-5391", new ProductInfo("MED-5391", "Insulin glargine", "100 units/mL", "prefilled pen", "subcutaneous"), 48, 8m, 120),
        new("MED-6402", new ProductInfo("MED-6402", "Apixaban", "5 mg", "tablet", "oral"), 900, 60m, 400)
    ];

    public static bool IsValid(string? id) => id is null || All.Any(x => x.Id == id);

    public static Entry Get(string? id) => All.Single(x => x.Id == (id ?? All[0].Id));

    public static IReadOnlyList<MedicineAvailabilityInfo> Snapshot() => All
        .Select(item => new MedicineAvailabilityInfo(item.Id, item.Product,
            new StockInfo(item.OnHand, item.DailyDemand, (int)Math.Ceiling(item.OnHand / item.DailyDemand), SampledAt),
            SupplyForecasting.CreateSynthetic(item, SampledAt)))
        .ToArray();
}

public static class SupplyRules
{
    public static bool StockEvidenceIsUsable(string scenario, DateTimeOffset observedAt, DateTimeOffset now) =>
        observedAt <= now.AddMinutes(5);

    // Assess supplier evidence against the immutable synthetic snapshot, not the current time.
    public static DateTimeOffset EvidenceTime(string scenario, DateTimeOffset observedAt, DateTimeOffset now) =>
        observedAt;

    public static bool CanStartInvestigation(SupplyCase item) =>
        item.Receipt is null && (item.Status is "open" or "failed" ||
            (item.Status == "awaitingApproval" && item.Approval is { Status: "pending", RequiresReassessment: true }
                && item.Proposal is not null));

    public static bool IsCurrentCase(SupplyCase item) =>
        item.Receipt is null && item.Status is not ("superseded" or "simulated" or "rejected" or "completed" or "expired");

    public static SupplyCase SupersedeCase(SupplyCase item, SupplyCase retained, DateTimeOffset now, string actor)
    {
        if (item.Id == retained.Id || !string.Equals(item.Product.Code, retained.Product.Code, StringComparison.OrdinalIgnoreCase) ||
            item.Status is not ("open" or "awaitingApproval") || !IsCurrentCase(retained) || item.Receipt is not null)
            throw new InvalidOperationException("Only an open or pending duplicate of the retained current case can be superseded.");
        return item with
        {
            Status = "superseded", Version = item.Version + 1, UpdatedAt = now,
            Activity = item.Activity.Append(new ActivityInfo(now, actor, "superseded",
                $"Case superseded by {retained.Id}; the original evidence, recommendation and history are retained.")).ToArray()
        };
    }

    public static IReadOnlyList<AllocationInfo> Allocate(IReadOnlyList<(string Region, int Demand)> demand, int available)
    {
        ArgumentNullException.ThrowIfNull(demand);
        if (available < 0 || demand.Any(x => x.Demand < 0))
            throw new ArgumentOutOfRangeException(nameof(available), "Stock and demand must not be negative.");
        var total = demand.Sum(x => (long)x.Demand);
        var remaining = (int)Math.Min(available, total);
        var result = new List<AllocationInfo>(demand.Count);
        foreach (var item in demand)
        {
            var portion = Math.Min(item.Demand, remaining);
            result.Add(new AllocationInfo(item.Region, item.Demand, portion));
            remaining -= portion;
        }
        return result;
    }

    public static IReadOnlyList<CandidateInfo> AssessCandidates(ProductInfo requested, IEnumerable<CandidateInfo> candidates,
        DateTimeOffset now, TimeSpan maxAge)
    {
        return candidates.Select(candidate =>
        {
            var reason = candidate.AvailableUnits <= 0 ? "No available units."
                : candidate.ObservedAt < now - maxAge ? "Supplier evidence is stale."
                : !Compatible(requested, candidate) ? "Product strength, formulation or route is incompatible."
                : "Fresh compatible stock.";
            return candidate with { Eligible = reason == "Fresh compatible stock.", Reason = reason };
        }).ToArray();
    }

    public static bool Compatible(ProductInfo product, CandidateInfo candidate) =>
        string.Equals(product.Code, candidate.ProductCode, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(product.Strength, candidate.Strength, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(product.Formulation, candidate.Formulation, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(product.Route, candidate.Route, StringComparison.OrdinalIgnoreCase);

    public static ForecastInfo ProjectForecast(SourceRelease source)
    {
        if (source.Outlook is null)
        {
            var cover = (int)Math.Ceiling(source.Stock.OnHand / source.Stock.DailyDemand);
            return new(cover, cover <= 3 ? "high" : cover <= 7 ? "moderate" : "low", "Deterministic inventory balance");
        }
        var weeks = source.Outlook.Forecast;
        if (source.Outlook.AsOf != source.Stock.ObservedAt || weeks is null || weeks.Count != 26)
            throw new InvalidDataException("A complete source-bound 26-week outlook is required.");
        decimal balance = source.Stock.OnHand;
        for (var i = 0; i < weeks.Count; i++)
        {
            var week = weeks[i];
            balance += week.PlannedReceipts - week.Demand;
            if (week.Week != i + 1 || week.WeekEnding != source.Outlook.AsOf.AddDays(7 * (i + 1)) ||
                week.Demand < 0 || week.PlannedReceipts < 0 || Math.Abs(balance - week.NetStock) > 0.15m)
                throw new InvalidDataException("The case outlook violates chronology or supply conservation.");
        }
        int? days = source.Stock.OnHand == 0 ? 0 : weeks.FirstOrDefault(w => w.NetStock <= 0)?.Week * 7;
        return new(days, days <= 21 ? "high" : days <= 56 ? "moderate" : "low",
            "Published receipt-aware 26-week balance; dates are week-ending estimates");
    }

    public static CriticalityInfo ScoreCriticality(int daysCover, int essentiality,
        IReadOnlyList<AllocationInfo> regionalDemand)
    {
        ArgumentNullException.ThrowIfNull(regionalDemand);
        var affectedRegions = regionalDemand.Count(region => region.Demand > 0);
        var factors = new List<string>();
        var score = Math.Clamp(essentiality, 1, 5) * 10;
        if (daysCover <= 3) { score += 30; factors.Add("Cover is three days or less."); }
        else if (daysCover <= 7) { score += 20; factors.Add("Cover is seven days or less."); }
        else factors.Add("More than seven days of stock cover.");
        score += Math.Clamp(affectedRegions, 0, 5) * 5;
        factors.Add($"Synthetic essentiality rating {Math.Clamp(essentiality, 1, 5)} of 5.");
        var shortfallRegionCount = Math.Clamp(affectedRegions, 0, 5);
        var regionLabel = shortfallRegionCount == 1 ? "region" : "regions";
        factors.Add($"{shortfallRegionCount} {regionLabel} with projected shortfall.");
        score = Math.Min(100, score);
        return new CriticalityInfo(score, score >= 80 ? "critical" : score >= 55 ? "high" : score >= 30 ? "moderate" : "low", factors);
    }

    public static string Hash(object value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(value)))).ToLowerInvariant();

    // Keep the legacy timestamp field readable by earlier API versions; it is not a deadline.
    public static ProposalInfo BuildProposal(int version, string summary, object facts) =>
        new(version, Hash(new { version, summary, facts }), DateTimeOffset.MaxValue, summary);

    public static string? PriceShockReviewReason(SourceRelease source)
    {
        if (FabricScenarioData.IsPriceShockRelease(source.ReleaseId))
        {
            var stocked = source.Suppliers.Where(supplier => supplier.AvailableUnits > 0).ToArray();
            if (stocked.Length != 1 || stocked[0].Quote is not { } quote || quote.Currency != "GBP" ||
                quote.UsualUnitPrice <= 0 || quote.UsualUnitPrice > decimal.MaxValue / 3m ||
                quote.OfferedUnitPrice != quote.UsualUnitPrice * 3m ||
                source.Suppliers.Any(supplier => supplier.Id != stocked[0].Id && supplier.AvailableUnits != 0))
                throw new InvalidDataException("Price-shock evidence must contain one stocked supplier with a 3x usual-price quote.");

            var offeredPrice = quote.OfferedUnitPrice.ToString("0.##", CultureInfo.InvariantCulture);
            var usualPrice = quote.UsualUnitPrice.ToString("0.##", CultureInfo.InvariantCulture);
            return $"Human review required: {stocked[0].Supplier} is the only supplier with available stock and its synthetic quote is £{offeredPrice} per unit, three times its usual price of £{usualPrice}. Availability and pricing are scenario assumptions, not supplier commitments or purchase authorisation.";
        }

        foreach (var supplier in source.Suppliers.Where(supplier => supplier.Quote is not null))
        {
            var quote = supplier.Quote!;
            if (quote.Currency != "GBP" || quote.UsualUnitPrice <= 0 || quote.OfferedUnitPrice <= 0)
                return $"Human review required: {supplier.Supplier} has an invalid recorded price. Check the source evidence.";
            if (quote.UsualUnitPrice <= decimal.MaxValue / 3m && quote.OfferedUnitPrice >= quote.UsualUnitPrice * 3m)
            {
                var offeredPrice = quote.OfferedUnitPrice.ToString("0.##", CultureInfo.InvariantCulture);
                var usualPrice = quote.UsualUnitPrice.ToString("0.##", CultureInfo.InvariantCulture);
                return $"Human review required: {supplier.Supplier}'s recorded synthetic quote is £{offeredPrice} per unit, at least three times its usual price of £{usualPrice}. Availability and pricing are scenario assumptions, not supplier commitments or purchase authorisation.";
            }
        }
        return null;
    }

    public static bool CanAutomaticallyHandle(SourceRelease source, AgentOutput output, MetricsInfo metrics, DateTimeOffset now)
    {
        var specialists = output.Specialists;
        return StockEvidenceIsUsable(source.Scenario, source.Stock.ObservedAt, now) &&
            output.Forecast.Risk == "low" &&
            (output.Forecast.DaysUntilStockout is null or > 56) && output.Criticality.Level != "critical" &&
            output.Candidates.Any(candidate => candidate.Eligible && candidate.AvailableUnits > 0) &&
            PriceShockReviewReason(source) is null &&
            !output.Summary.StartsWith("Human review required:", StringComparison.OrdinalIgnoreCase) &&
            specialists is { Count: 5 } &&
            specialists.All(specialist => specialist.ExecutionMode == "Azure OpenAI" &&
                specialist.Metrics is { ModelCalls: > 0 } && !string.IsNullOrWhiteSpace(specialist.Model)) &&
            metrics.ModelCalls == specialists.Sum(specialist => (long)specialist.Metrics!.ModelCalls) &&
            metrics.InputTokens == specialists.Sum(specialist => (long)specialist.Metrics!.InputTokens) &&
            metrics.OutputTokens == specialists.Sum(specialist => (long)specialist.Metrics!.OutputTokens) &&
            metrics.ToolCalls == specialists.Sum(specialist => (long)specialist.Metrics!.ToolCalls);
    }

    public static SupplyCase ReopenExpiredForReview(SupplyCase item, DateTimeOffset now, string actor)
    {
        if (item.Status != "expired" || item.Approval?.Status != "expired" ||
            item.Proposal is not { } proposal || proposal.ExpiresAt > now || item.Receipt is not null)
            throw new InvalidOperationException("Only an expired, unexecuted proposal can be reopened.");
        var previousDeadline = proposal.ExpiresAt.ToString("O", CultureInfo.InvariantCulture);
        return item with
        {
            Status = "awaitingApproval", Version = item.Version + 1, UpdatedAt = now,
            Approval = new ApprovalInfo("pending", null, null,
                "Reopened for human review; reassess using the existing evidence before a decision.", true),
            Activity = item.Activity.Append(new ActivityInfo(now, actor, "reopened",
                $"Expired case reopened for human review. The previous deadline was {previousDeadline}; reassessment is required before a decision.")).ToArray()
        };
    }

    public static bool CanExecute(SupplyCase item, int expectedVersion, string proposalHash, DateTimeOffset now)
    {
        if (item.Version != expectedVersion || item.Status != "approved" || item.Approval?.Status != "approved" ||
            item.Approval.RequiresReassessment ||
            !StockEvidenceIsUsable(item.Scenario, item.Stock.ObservedAt, now) ||
            item.Proposal is not { } proposal || proposal.Version > item.Version ||
            proposal.Hash != proposalHash || item.Receipt is not null || item.Evidence.Count == 0)
            return false;
        var fingerprint = item.Evidence[0].Hash;
        if (string.IsNullOrWhiteSpace(fingerprint) || item.Evidence.Any(e => e.Hash != fingerprint)) return false;
        var facts = new { sourceHash = fingerprint, item.Forecast, item.Criticality, item.Candidates, item.Allocation };
        var expected = BuildProposal(proposal.Version, proposal.Summary, facts);
        if (expected.Hash != proposal.Hash ||
            item.Candidates.Any(c => c.Eligible &&
                c.ObservedAt < EvidenceTime(item.Scenario, item.Stock.ObservedAt, now).AddHours(-24)) ||
            item.Allocation.Any(a => a.Allocated < 0 || a.Allocated > a.Demand) ||
            item.Allocation.Sum(a => a.Allocated) > item.Candidates.Where(c => c.Eligible).Sum(c => c.AvailableUnits))
            return false;
        return true;
    }

    public static void ValidateOutput(AgentOutput output, SourceRelease source) =>
        ValidateOutput(output, source, allowUnrecordedLegacySpecialists: false);

    public static void ValidateLegacyOutput(AgentOutput output, SourceRelease source) =>
        ValidateOutput(output, source, allowUnrecordedLegacySpecialists: true);

    private static void ValidateOutput(AgentOutput output, SourceRelease source, bool allowUnrecordedLegacySpecialists)
    {
        ArgumentNullException.ThrowIfNull(output);
        if (output.Forecast is null || output.Criticality is null || output.Criticality.Factors is null ||
            output.Candidates is null || output.Allocation is null || output.Communication is null ||
            output.Communication.English is null || output.Communication.Norwegian is null ||
            output.Summary is null || output.ToolsUsed is null ||
            output.Candidates.Any(candidate => candidate is null) || output.Allocation.Any(allocation => allocation is null))
            throw new InvalidDataException("Model response omitted required fields.");
        var expectedForecast = ProjectForecast(source);
        var expectedCriticality = ScoreCriticality(source.Stock.DaysCover, 4, source.RegionalDemand);
        var evidenceTime = EvidenceTime(source.Scenario, source.Stock.ObservedAt, DateTimeOffset.UtcNow);
        if (output.Forecast != expectedForecast ||
            output.Criticality.Score != expectedCriticality.Score ||
            output.Criticality.Level != expectedCriticality.Level ||
            !output.Criticality.Factors.SequenceEqual(expectedCriticality.Factors))
            throw new InvalidDataException("Model output does not comply with explicit numeric rules.");
        if (output.Allocation.Any(a => a.Demand < 0 || a.Allocated < 0 || a.Allocated > a.Demand) ||
            output.Allocation.Sum(a => a.Allocated) > source.Suppliers.Where(s => s.AvailableUnits > 0 &&
                Compatible(source.Product, s) && s.ObservedAt >= evidenceTime.AddHours(-24)).Sum(s => s.AvailableUnits) ||
            output.Allocation.Count != source.RegionalDemand.Count ||
            output.Allocation.Select(a => a.Region).Distinct(StringComparer.Ordinal).Count() != source.RegionalDemand.Count ||
            output.Allocation.Any(a => !source.RegionalDemand.Any(d => d.Region == a.Region && d.Demand == a.Demand)))
            throw new InvalidDataException("Model allocation violates stock conservation.");
        var assessed = AssessCandidates(source.Product, source.Suppliers, evidenceTime, TimeSpan.FromHours(24));
        if (output.Candidates.Count != assessed.Count || output.Candidates.Select(c => c.Id).Distinct().Count() != assessed.Count ||
            output.Candidates.Any(c => !assessed.Any(s => c == s)))
            throw new InvalidDataException("Model output changed supplier evidence or eligibility.");
        if (output.Communication.English.Length is 0 or > 2000 || output.Communication.Norwegian.Length is 0 or > 2000)
            throw new InvalidDataException("Model communication drafts must contain 1-2000 characters in each language.");
        if (!output.Communication.English.Contains(source.Product.Name, StringComparison.OrdinalIgnoreCase) ||
            !output.Communication.Norwegian.Contains(source.Product.Name, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Model communication drafts must preserve the exact source product name in both languages.");
        if (output.Summary.Length > 1000 || output.ToolsUsed.Count > 10 ||
            output.ToolsUsed.Any(t => t is not ("supplier_catalogue" or "supplier_list" or "supplier_read")))
            throw new InvalidDataException("Model output exceeds schema limits.");
        if (output.Specialists is null && allowUnrecordedLegacySpecialists)
            return;
        if (output.Specialists is not { } specialists)
            throw new InvalidDataException("A completed investigation requires five independently recorded specialist outputs.");
        else
        {
            string[] expected = ["Prediction", "Criticality", "Sourcing", "Allocation", "Communication"];
            if (specialists.Count != expected.Length || specialists.Any(x => x is null) ||
                !specialists.Select(x => x.Name).SequenceEqual(expected, StringComparer.Ordinal) ||
                specialists.Any(x => x is null || x.Status != "completed" || string.IsNullOrWhiteSpace(x.Summary) ||
                    x.Summary.Length > 900 || x.ToolsUsed?.Any(t => t is not ("supplier_catalogue" or "supplier_list" or "supplier_read")) == true ||
                    x.Metrics is { InputTokens: < 0 } or { OutputTokens: < 0 } or { DurationMs: < 0 } or { ModelCalls: < 0 } or { ToolCalls: < 0 }))
                throw new InvalidDataException("Specialist outputs are incomplete or exceed their evidence bounds.");
            var live = specialists.All(x => x.ExecutionMode == "Azure OpenAI" &&
                x.Metrics is { ModelCalls: > 0 } && !string.IsNullOrWhiteSpace(x.Model));
            var replay = specialists.All(x => x.ExecutionMode == "Replay · rule-based" &&
                x.Metrics is null && x.ToolsUsed is null);
            if (!live && !replay)
                throw new InvalidDataException("Specialist execution mode and observed model/tool evidence are inconsistent.");
            var observedTools = specialists.SelectMany(x => x.ToolsUsed ?? [])
                .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal);
            if (!observedTools.SequenceEqual(output.ToolsUsed.Order(StringComparer.Ordinal), StringComparer.Ordinal))
                throw new InvalidDataException("Investigation tool summary does not match the specialist trace.");
            if (replay && output.ToolsUsed.Count != 0)
                throw new InvalidDataException("Rule-based replay cannot report executed supplier tools.");
            if (live && specialists.Where(x => x.Name != "Sourcing")
                    .Any(x => x.Metrics!.ToolCalls != 0 || x.ToolsUsed?.Count > 0))
                throw new InvalidDataException("Supplier tools are only authorised for the sourcing specialist.");
            if (live && specialists.Any(x => x.Metrics!.ToolCalls < (x.ToolsUsed?.Distinct(StringComparer.Ordinal).Count() ?? 0)))
                throw new InvalidDataException("Specialist tool counts do not match the recorded tool names.");
            if (live && new[] { "supplier_catalogue", "supplier_list" }
                    .Any(tool => specialists[2].ToolsUsed?.Contains(tool, StringComparer.Ordinal) != true))
                throw new InvalidDataException("Sourcing specialist did not inspect all required supplier evidence.");
        }
    }
}

public static class SyntheticSourceGenerator
{
    public static SourceRelease Create(string scenario, DateTimeOffset now, string? medicineId = null)
    {
        if (!ScenarioCatalog.All.Any(x => x.Id == scenario)) throw new ArgumentException("Unknown generated application scenario.", nameof(scenario));
        if (!MedicineCatalog.IsValid(medicineId)) throw new ArgumentException("Unknown synthetic medicine.", nameof(medicineId));
        var medicine = MedicineCatalog.Get(medicineId);
        var product = medicine.Product;
        var observed = scenario == "stale-supplier" ? now.AddDays(-8) : now.AddMinutes(-15);
        var supplierAUnits = (int)Math.Ceiling(medicine.SupplierUnits * 120m / 195m);
        var supplierBUnits = medicine.SupplierUnits - supplierAUnits;
        var suppliers = new List<CandidateInfo>
        {
            new("sup-a", "Nordic Medical Supply", product.Code, product.Strength,
                scenario == "incompatible-formulation" ? "incompatible sample form" : product.Formulation, product.Route,
                scenario == "no-alternative" ? 0 : supplierAUnits, 2, observed, false, ""),
            new("sup-b", "Arctic Health Wholesale", product.Code, product.Strength,
                scenario == "incompatible-formulation" ? "incompatible sample form" : product.Formulation, product.Route,
                scenario == "no-alternative" ? 0 : supplierBUnits, 4, observed, false, "")
        };
        var stock = new StockInfo(medicine.OnHand, medicine.DailyDemand,
            (int)Math.Ceiling(medicine.OnHand / medicine.DailyDemand), now.AddMinutes(-10));
        var demand = new[] { new AllocationInfo("North", 80, 0), new AllocationInfo("Central", 60, 0), new AllocationInfo("South", 40, 0) };
        var releaseId = $"{scenario}-{now:yyyyMMddHHmmssfff}";
        var evidence = new[]
        {
            new EvidenceInfo($"release-{releaseId}", "Synthetic supplier release", "Synthetic catalogue", "", now),
            new EvidenceInfo($"stock-{releaseId}", "Synthetic stock snapshot", "Synthetic inventory", "", now.AddMinutes(-10))
        };
        var releasePayload = new { scenario, product, stock, suppliers, demand, evidence };
        var hash = SupplyRules.Hash(releasePayload);
        evidence = evidence.Select(x => x with { Hash = hash }).ToArray();
        return new SourceRelease(scenario, releaseId, hash, now, product, stock, suppliers, demand, evidence);
    }

    public static bool Verify(SourceRelease release)
    {
        var evidence = release.Evidence.Select(item => item with { Hash = "" }).ToArray();
        var expected = Fingerprint(release.Scenario, release.Product, release.Stock,
            release.Suppliers, release.RegionalDemand, evidence, release.Outlook);
        return expected == release.Hash && release.Evidence.Count > 0 &&
               release.Evidence.All(item => item.Hash == release.Hash);
    }

    public static string Fingerprint(string scenario, ProductInfo product, StockInfo stock,
        IReadOnlyList<CandidateInfo> suppliers, IReadOnlyList<AllocationInfo> demand,
        IReadOnlyList<EvidenceInfo> evidence, SupplyOutlook? outlook) =>
        outlook is null ? SupplyRules.Hash(new { scenario, product, stock, suppliers, demand, evidence })
            : SupplyRules.Hash(new { scenario, product, stock, suppliers, demand, evidence, outlook });
}
