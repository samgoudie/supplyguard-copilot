using System.Security.Cryptography;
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

    public static bool IsValid(string id) => All.Any(x => x.Id == id);
}

public static class SupplyRules
{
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

    public static CriticalityInfo ScoreCriticality(int daysCover, int essentiality, int affectedRegions)
    {
        var factors = new List<string>();
        var score = Math.Clamp(essentiality, 1, 5) * 10;
        if (daysCover <= 3) { score += 30; factors.Add("Cover is three days or less."); }
        else if (daysCover <= 7) { score += 20; factors.Add("Cover is seven days or less."); }
        else factors.Add("More than seven days of stock cover.");
        score += Math.Clamp(affectedRegions, 0, 5) * 5;
        factors.Add($"Synthetic essentiality rating {Math.Clamp(essentiality, 1, 5)} of 5.");
        factors.Add($"{Math.Clamp(affectedRegions, 0, 5)} regions affected.");
        score = Math.Min(100, score);
        return new CriticalityInfo(score, score >= 80 ? "critical" : score >= 55 ? "high" : score >= 30 ? "moderate" : "low", factors);
    }

    public static string Hash(object value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(value)))).ToLowerInvariant();

    public static ProposalInfo BuildProposal(int version, string summary, object facts, DateTimeOffset now, TimeSpan ttl)
    {
        if (ttl <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(ttl));
        return new ProposalInfo(version, Hash(new { version, summary, facts }), now.Add(ttl), summary);
    }

    public static bool CanExecute(SupplyCase item, int expectedVersion, string proposalHash, DateTimeOffset now)
    {
        if (item.Version != expectedVersion || item.Status != "approved" || item.Approval?.Status != "approved" ||
            item.Proposal is not { } proposal || proposal.Version > item.Version ||
            proposal.Hash != proposalHash || proposal.ExpiresAt <= now || item.Receipt is not null || item.Evidence.Count == 0)
            return false;
        var fingerprint = item.Evidence[0].Hash;
        if (string.IsNullOrWhiteSpace(fingerprint) || item.Evidence.Any(e => e.Hash != fingerprint)) return false;
        var facts = new { sourceHash = fingerprint, item.Forecast, item.Criticality, item.Candidates, item.Allocation };
        var expected = BuildProposal(proposal.Version, proposal.Summary, facts,
            proposal.ExpiresAt.AddHours(-4), TimeSpan.FromHours(4));
        if (expected.Hash != proposal.Hash ||
            item.Candidates.Any(c => c.Eligible && c.ObservedAt < now.AddHours(-24)) ||
            item.Allocation.Any(a => a.Allocated < 0 || a.Allocated > a.Demand) ||
            item.Allocation.Sum(a => a.Allocated) > item.Candidates.Where(c => c.Eligible).Sum(c => c.AvailableUnits))
            return false;
        return true;
    }

    public static void ValidateOutput(AgentOutput output, SourceRelease source)
    {
        ArgumentNullException.ThrowIfNull(output);
        if (output.Forecast is null || output.Criticality is null || output.Criticality.Factors is null ||
            output.Candidates is null || output.Allocation is null || output.Communication is null ||
            output.Communication.English is null || output.Communication.Norwegian is null ||
            output.Summary is null || output.ToolsUsed is null ||
            output.Candidates.Any(candidate => candidate is null) || output.Allocation.Any(allocation => allocation is null))
            throw new InvalidDataException("Model response omitted required fields.");
        var expectedDays = (int)Math.Ceiling(source.Stock.OnHand / source.Stock.DailyDemand);
        var expectedCriticality = ScoreCriticality(source.Stock.DaysCover, 4, source.RegionalDemand.Count);
        var expectedRisk = expectedDays <= 3 ? "high" : expectedDays <= 7 ? "moderate" : "low";
        if (output.Forecast.DaysUntilStockout != expectedDays ||
            output.Forecast.Risk != expectedRisk || output.Forecast.Method != "Deterministic inventory balance" ||
            output.Criticality.Score != expectedCriticality.Score ||
            output.Criticality.Level != expectedCriticality.Level ||
            !output.Criticality.Factors.SequenceEqual(expectedCriticality.Factors))
            throw new InvalidDataException("Model output does not comply with explicit numeric rules.");
        if (output.Allocation.Any(a => a.Demand < 0 || a.Allocated < 0 || a.Allocated > a.Demand) ||
            output.Allocation.Sum(a => a.Allocated) > source.Suppliers.Where(s => s.AvailableUnits > 0 &&
                Compatible(source.Product, s) && s.ObservedAt >= DateTimeOffset.UtcNow.AddHours(-24)).Sum(s => s.AvailableUnits) ||
            output.Allocation.Count != source.RegionalDemand.Count ||
            output.Allocation.Select(a => a.Region).Distinct(StringComparer.Ordinal).Count() != source.RegionalDemand.Count ||
            output.Allocation.Any(a => !source.RegionalDemand.Any(d => d.Region == a.Region && d.Demand == a.Demand)))
            throw new InvalidDataException("Model allocation violates stock conservation.");
        var assessed = AssessCandidates(source.Product, source.Suppliers, DateTimeOffset.UtcNow, TimeSpan.FromHours(24));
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
    }
}

public static class SyntheticSourceGenerator
{
    public static SourceRelease Create(string scenario, DateTimeOffset now)
    {
        if (!ScenarioCatalog.IsValid(scenario)) throw new ArgumentException("Unknown scenario.", nameof(scenario));
        var product = new ProductInfo("MED-1042", "Amoxicillin", "500 mg", "capsule", "oral");
        var observed = scenario == "stale-supplier" ? now.AddDays(-8) : now.AddMinutes(-15);
        var suppliers = new List<CandidateInfo>
        {
            new("sup-a", "Nordic Medical Supply", "MED-1042", "500 mg",
                scenario == "incompatible-formulation" ? "suspension" : "capsule", "oral",
                scenario == "no-alternative" ? 0 : 120, 2, observed, false, ""),
            new("sup-b", "Arctic Health Wholesale", "MED-1042", "500 mg",
                scenario == "incompatible-formulation" ? "suspension" : "capsule", "oral",
                scenario == "no-alternative" ? 0 : 75, 4, observed, false, "")
        };
        var stock = new StockInfo(160, 40m, 4, now.AddMinutes(-10));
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
        var payload = new
        {
            scenario = release.Scenario, product = release.Product, stock = release.Stock,
            suppliers = release.Suppliers, demand = release.RegionalDemand, evidence
        };
        var expected = SupplyRules.Hash(payload);
        return expected == release.Hash && release.Evidence.Count > 0 &&
               release.Evidence.All(item => item.Hash == release.Hash);
    }
}
