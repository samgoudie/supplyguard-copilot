using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using SupplyGuard.Core;
using Xunit;

namespace SupplyGuard.Core.Tests;

public sealed class MedicineResearchTests
{
    private const string Response = """
        {"total":1,"results":[{
          "title":"Medicine &amp; batch notice","description":"Publisher's description.",
          "link":"/drug-device-alerts/medicine-batch-notice","format":"medical_safety_alert",
          "public_timestamp":"2026-11-05T12:03:40Z",
          "organisations":[{"slug":"medicines-and-healthcare-products-regulatory-agency"}]
        }]}
        """;

    [Fact]
    public async Task SearchUsesOnlyTrustedPublisherAndPreservesSourceDates()
    {
        Uri? requested = null;
        using var http = Client(request => { requested = request.RequestUri; return Json(Response); });
        var result = await new MedicineResearch(http).SearchAsync("Amoxicillin & clavulanate", CancellationToken.None);
        Assert.NotNull(requested);
        Assert.Equal("www.gov.uk", requested.Host);
        Assert.Contains("filter_format=medical_safety_alert", requested.Query);
        Assert.Contains("q=Amoxicillin%20%26%20clavulanate", requested.Query);
        var article = Assert.Single(result.Articles);
        Assert.Equal("Medicine & batch notice", article.Title);
        Assert.Equal("https://www.gov.uk/drug-device-alerts/medicine-batch-notice", article.Url);
        Assert.Equal(DateTimeOffset.Parse("2026-11-05T12:03:40Z"), article.PublishedAt);
        Assert.NotEqual(article.PublishedAt, result.RetrievedAt);
    }

    [Fact]
    public async Task EmptyPublisherResultsAreNotAnInventedSearchSuccess()
    {
        using var http = Client(_ => Json("""{"total":0,"results":[]}"""));
        var result = await new MedicineResearch(http).SearchAsync("Amoxicillin", CancellationToken.None);
        Assert.Equal(0, result.TotalMatches);
        Assert.Empty(result.Articles);
    }

    [Theory]
    [InlineData("link", "//untrusted.invalid/drug-device-alerts/notice")]
    [InlineData("link", "https://untrusted.invalid/drug-device-alerts/notice")]
    [InlineData("link", "/government/unrelated")]
    [InlineData("link", "/drug-device-alerts/../government/unrelated")]
    [InlineData("format", "news_article")]
    [InlineData("public_timestamp", "0001-01-01T00:00:00Z")]
    public async Task UnverifiedSourcesFailExplicitly(string field, string value)
    {
        var document = JsonNode.Parse(Response)!;
        document["results"]![0]![field] = value;
        using var http = Client(_ => Json(document.ToJsonString()));
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            new MedicineResearch(http).SearchAsync("Amoxicillin", CancellationToken.None));
    }

    [Fact]
    public async Task MissingFieldsAndPublisherFailuresNeverBecomeEmptyResults()
    {
        using var malformed = Client(_ => Json("""{"results":[]}"""));
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            new MedicineResearch(malformed).SearchAsync("Amoxicillin", CancellationToken.None));
        using var unavailable = Client(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        await Assert.ThrowsAsync<HttpRequestException>(() =>
            new MedicineResearch(unavailable).SearchAsync("Amoxicillin", CancellationToken.None));
    }

    private static HttpResponseMessage Json(string content) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(content, Encoding.UTF8, "application/json")
    };

    private static HttpClient Client(Func<HttpRequestMessage, HttpResponseMessage> respond) => new(new Handler(respond));
    private sealed class Handler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            Task.FromResult(respond(request));
    }
}
