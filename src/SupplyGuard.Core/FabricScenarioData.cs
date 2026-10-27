using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace SupplyGuard.Core;

public sealed record DataSourceInfo(string Provider, string SourceKind, string Label, string? ReleaseId,
    string? Sha256, DateTimeOffset? ObservedAt, DateTimeOffset? PublishedAt, string Health, string Detail);
public sealed record FabricServingManifest(int SchemaVersion, string SourceKind, string ReleaseId, string BlobName,
    string Sha256, DateTimeOffset AsOf, string SourceHash, DateTimeOffset PublishedAt, string WorkspaceId,
    string LakehouseId, string RunMode, int ServingBytes, Dictionary<string, long> RowCounts,
    bool PrivateReadWriteVerified);
public sealed record FabricScenarioConfig(
    [property: JsonPropertyName("as_of")] string AsOf,
    [property: JsonPropertyName("source_hash")] string SourceHash,
    int Products, int Sites, int Suppliers, int Days, int Seed);
public sealed record FabricMedicine(string Id, ProductInfo Product, StockInfo Stock, SupplyOutlook Outlook,
    IReadOnlyList<CandidateInfo> Suppliers, IReadOnlyList<AllocationInfo> RegionalDemand);
public sealed record FabricServingRelease(int SchemaVersion, string SourceKind, string ReleaseId, string SourceHash,
    DateTimeOffset AsOf, DateTimeOffset PublishedAt, string WorkspaceId, string LakehouseId,
    FabricScenarioConfig Config, IReadOnlyList<FabricMedicine> Medicines, Dictionary<string, long> RowCounts);

public sealed class FabricScenarioData
{
    public const string ScenarioId = "fabric-scenario";
    public static readonly ScenarioInfo Scenario = new(ScenarioId, "Published Fabric dataset",
        "Investigate the selected medicine from the verified generated dataset; published facts are not changed.");
    public static readonly TimeSpan MaximumObservationAge = TimeSpan.FromHours(24);
    public FabricServingManifest Manifest { get; }
    public FabricServingRelease Release { get; }
    public DataSourceInfo Source => new("Fabric", ScenarioId, "Fabric Lakehouse - generated operations",
        Manifest.ReleaseId, Manifest.Sha256, Manifest.AsOf, Manifest.PublishedAt, "current",
        "Generated operational records, not connected business feeds or clinical guidance. Daily observations expire after 24 hours.");

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private FabricScenarioData(FabricServingManifest manifest, FabricServingRelease release) =>
        (Manifest, Release) = (manifest, release);

    public static FabricServingManifest ParseManifest(ReadOnlySpan<byte> content)
    {
        var manifest = JsonSerializer.Deserialize<FabricServingManifest>(content, Json)
            ?? throw new InvalidDataException("Fabric publication manifest is missing.");
        if (manifest.SchemaVersion != 1 || manifest.SourceKind != ScenarioId || manifest.RunMode != "full" ||
            !manifest.PrivateReadWriteVerified || manifest.ReleaseId is null ||
            !Regex.IsMatch(manifest.ReleaseId, "^sg-[0-9a-f]{24}$", RegexOptions.CultureInvariant) ||
            manifest.BlobName != $"release-{manifest.ReleaseId}.json" || !IsHash(manifest.Sha256) ||
            !IsHash(manifest.SourceHash) || !Guid.TryParse(manifest.WorkspaceId, out _) ||
            !Guid.TryParse(manifest.LakehouseId, out _) || manifest.ServingBytes is <= 0 or > 4_194_304 ||
            manifest.RowCounts is null)
            throw new InvalidDataException("Fabric publication manifest failed identity, completeness or integrity checks.");
        return manifest;
    }

    public static FabricScenarioData Parse(FabricServingManifest manifest, byte[] payload, DateTimeOffset now)
    {
        if (payload.Length != manifest.ServingBytes ||
            Convert.ToHexString(SHA256.HashData(payload)).ToLowerInvariant() != manifest.Sha256)
            throw new InvalidDataException("Fabric serving release length or SHA-256 does not match its manifest.");
        var release = JsonSerializer.Deserialize<FabricServingRelease>(payload, Json)
            ?? throw new InvalidDataException("Fabric serving release is missing.");
        if (release.SchemaVersion != 1 || release.SourceKind != ScenarioId ||
            release.ReleaseId != manifest.ReleaseId || release.SourceHash != manifest.SourceHash ||
            release.AsOf != manifest.AsOf || release.PublishedAt != manifest.PublishedAt ||
            release.WorkspaceId != manifest.WorkspaceId || release.LakehouseId != manifest.LakehouseId ||
            release.Config is not { Products: 50, Sites: 10, Suppliers: 5, Days: 1095 } ||
            release.Config.SourceHash != manifest.SourceHash ||
            release.Config.AsOf != manifest.AsOf.ToString("yyyy-MM-dd") ||
            release.RowCounts is null || release.RowCounts.Count != 14 ||
            release.RowCounts.Any(x => x.Value <= 0) ||
            release.RowCounts.Count != manifest.RowCounts.Count ||
            release.RowCounts.Any(x => !manifest.RowCounts.TryGetValue(x.Key, out var count) || count != x.Value) ||
            !HasCount("inventory_daily", 547500) || !HasCount("demand_daily", 547500) ||
            !HasCount("supplier_daily", 273750) || !HasCount("products", 50) ||
            !HasCount("sites", 10) || !HasCount("suppliers", 5) || !HasCount("forecast_weekly", 13000) ||
            release.Medicines is null || release.Medicines.Count != 50 ||
            release.Medicines.Select(x => x.Id).Distinct(StringComparer.Ordinal).Count() != 50)
            throw new InvalidDataException("Fabric serving release is incomplete or disagrees with its publication manifest.");
        foreach (var medicine in release.Medicines)
            ValidateMedicine(medicine, manifest.AsOf);
        var data = new FabricScenarioData(manifest, release);
        data.EnsureCurrent(now);
        return data;

        bool HasCount(string name, long expected) => release.RowCounts.TryGetValue(name, out var count) && count == expected;
    }

    public void EnsureCurrent(DateTimeOffset now)
    {
        if (Manifest.AsOf > now.AddMinutes(5) || Manifest.PublishedAt > now.AddMinutes(5) ||
            Manifest.PublishedAt < Manifest.AsOf || now - Manifest.AsOf > MaximumObservationAge)
            throw new InvalidDataException("Fabric observations are stale or have invalid timestamps. Publish a current validated dataset; no application-generated fallback is used.");
    }

    public SourceRelease CreateSource(string medicineId, DateTimeOffset now)
    {
        EnsureCurrent(now);
        var medicine = Release.Medicines.SingleOrDefault(x => x.Id == medicineId)
            ?? throw new ArgumentException("Choose a medicine in the published dataset.", nameof(medicineId));
        var scenario = ScenarioId;
        var releaseId = $"fabric-{Guid.NewGuid():N}";
        var product = medicine.Product;
        var stock = medicine.Stock;
        var suppliers = medicine.Suppliers;
        var demand = medicine.RegionalDemand;
        var provenance = $"Generated Fabric dataset {Manifest.ReleaseId}; SHA-256 {Manifest.Sha256}";
        var evidence = new[]
        {
            new EvidenceInfo($"release-{releaseId}", "Published Fabric case source", provenance, "", now),
            new EvidenceInfo($"stock-{releaseId}", "Generated inventory observation", provenance, "", stock.ObservedAt)
        };
        var hash = SupplyRules.Hash(new { scenario, product, stock, suppliers, demand, evidence });
        return new SourceRelease(scenario, releaseId, hash, now, product, stock, suppliers, demand,
            evidence.Select(x => x with { Hash = hash }).ToArray());
    }

    private static bool IsHash(string? value) =>
        value is not null && Regex.IsMatch(value, "^[0-9a-f]{64}$", RegexOptions.CultureInvariant);

    private static void ValidateMedicine(FabricMedicine medicine, DateTimeOffset asOf)
    {
        if (medicine is null || medicine.Product is null || medicine.Stock is null || medicine.Outlook is null ||
            string.IsNullOrWhiteSpace(medicine.Id) || medicine.Id != medicine.Product.Code ||
            string.IsNullOrWhiteSpace(medicine.Product.Name) || string.IsNullOrWhiteSpace(medicine.Product.Strength) ||
            string.IsNullOrWhiteSpace(medicine.Product.Formulation) || string.IsNullOrWhiteSpace(medicine.Product.Route) ||
            medicine.Stock.OnHand < 0 || medicine.Stock.DailyDemand <= 0 || medicine.Stock.ObservedAt != asOf ||
            medicine.Stock.DaysCover != (int)Math.Ceiling(medicine.Stock.OnHand / medicine.Stock.DailyDemand) ||
            medicine.Suppliers is null || medicine.Suppliers.Count != 5 ||
            medicine.Suppliers.Select(x => x.Id).Distinct(StringComparer.Ordinal).Count() != 5 ||
            medicine.Suppliers.Any(x => x.AvailableUnits < 0 || x.LeadDays < 0 || x.ObservedAt > asOf) ||
            medicine.RegionalDemand is null || medicine.RegionalDemand.Count != 5 ||
            medicine.RegionalDemand.Select(x => x.Region).Distinct(StringComparer.Ordinal).Count() != 5 ||
            medicine.RegionalDemand.Any(x => x.Demand < 0 || x.Allocated != 0) ||
            medicine.Outlook.AsOf != asOf || string.IsNullOrWhiteSpace(medicine.Outlook.Method) ||
            string.IsNullOrWhiteSpace(medicine.Outlook.Limitations) || medicine.Outlook.History is null ||
            medicine.Outlook.History.Count < 26 || medicine.Outlook.Forecast is null ||
            medicine.Outlook.Forecast.Count != 26 || medicine.Outlook.Backtests is null ||
            medicine.Outlook.Backtests.Count != 2 ||
            medicine.Outlook.Backtests.Any(x => x.Origins <= 0 || x.ModelWape < 0 || x.BaselineWape < 0) ||
            medicine.Outlook.History.Any(x => x.WeekEnding >= asOf || x.Demand < 0 || x.ReceivedUnits < 0 || x.SupplierLeadDays < 0))
            throw new InvalidDataException("Fabric medicine facts, observations or forecasts are invalid.");
        decimal balance = medicine.Stock.OnHand;
        var previous = asOf;
        for (var i = 0; i < medicine.Outlook.Forecast.Count; i++)
        {
            var week = medicine.Outlook.Forecast[i];
            balance += week.PlannedReceipts - week.Demand;
            if (week.Week != i + 1 || week.WeekEnding <= previous || week.Demand < 0 || week.PlannedReceipts < 0 ||
                week.DemandLow < 0 || week.DemandLow > week.Demand || week.DemandHigh < week.Demand ||
                week.StockLow > week.NetStock || week.StockHigh < week.NetStock ||
                Math.Abs(balance - week.NetStock) > 0.15m)
                throw new InvalidDataException("Fabric forecast violates chronology, bounds or inventory conservation.");
            previous = week.WeekEnding;
        }
    }
}
