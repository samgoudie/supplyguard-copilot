using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace SupplyGuard.Core;

public sealed record ResearchArticle(string Title, string Summary, string Url, DateTimeOffset PublishedAt);
public sealed record ResearchAnswer(string Query, string Publisher, DateTimeOffset RetrievedAt,
    int TotalMatches, IReadOnlyList<ResearchArticle> Articles);

public sealed class MedicineResearch(HttpClient client)
{
    private const string Publisher = "medicines-and-healthcare-products-regulatory-agency";

    public async Task<ResearchAnswer> SearchAsync(string medicine, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(medicine);
        if (medicine.Length > 120 || medicine.Any(char.IsControl))
            throw new ArgumentException("Use a medicine name of at most 120 characters.", nameof(medicine));
        var uri = "https://www.gov.uk/api/search.json?filter_format=medical_safety_alert" +
            $"&filter_organisations={Publisher}&order=-public_timestamp&count=10&q={Uri.EscapeDataString(medicine)}";
        using var response = await client.GetAsync(uri, ct);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<SearchResponse>(ct)
            ?? throw new InvalidDataException("The regulator search returned no response.");
        if (result.Results is null || result.Results.Length > 10 || result.Total is null ||
            result.Total < result.Results.Length)
            throw new InvalidDataException("The regulator search returned an invalid result set.");
        var articles = result.Results.Select(item =>
        {
            if (string.IsNullOrWhiteSpace(item.Title) || item.Title.Length > 2000 ||
                item.Description?.Length > 12000 || item.PublicTimestamp == default ||
                item.Format != "medical_safety_alert" ||
                item.Organisations?.Any(organisation => organisation.Slug == Publisher) != true ||
                item.Link is null || !item.Link.StartsWith("/drug-device-alerts/", StringComparison.Ordinal) ||
                !Uri.TryCreate(new Uri("https://www.gov.uk"), item.Link, out var link) ||
                link.Scheme != "https" || link.Host != "www.gov.uk" ||
                !link.AbsolutePath.StartsWith("/drug-device-alerts/", StringComparison.Ordinal))
                throw new InvalidDataException("The regulator search returned an unverified source.");
            return new ResearchArticle(WebUtility.HtmlDecode(item.Title),
                WebUtility.HtmlDecode(item.Description ?? ""), link.AbsoluteUri, item.PublicTimestamp);
        }).ToArray();
        return new ResearchAnswer(medicine, "MHRA / GOV.UK", DateTimeOffset.UtcNow, result.Total.Value, articles);
    }

    private sealed record SearchResponse(SearchResult[]? Results, int? Total);
    private sealed record Organisation(string? Slug);
    private sealed record SearchResult(string? Title, string? Description, string? Link, string? Format,
        [property: JsonPropertyName("public_timestamp")] DateTimeOffset PublicTimestamp,
        Organisation[]? Organisations);
}
