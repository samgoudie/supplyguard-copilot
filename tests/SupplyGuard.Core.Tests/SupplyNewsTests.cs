using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Text.Json;
using Azure.Core;
using SupplyGuard.Core;
using Xunit;

namespace SupplyGuard.Core.Tests;

public sealed class SupplyNewsTests
{
    [Fact]
    public async Task KeylessNewsUsesOnlyPublicPresetQueryAndReturnsCitedParaphraseNotRawContent()
    {
        var handler = new Handler();
        var credential = new Credential();
        var service = Service(handler, credential);
        var result = await service.CreateAsync(new("cyber", 7), CancellationToken.None);
        var item = Assert.Single(result.Items);
        Assert.Equal("Synthetic Publisher", item.Source.Publisher);
        Assert.Equal("https://publisher.example/event", item.Source.Url);
        Assert.Equal("cyber", item.Topic);
        Assert.DoesNotContain("RAW-CONTENT-MARKER", JsonSerializer.Serialize(result));
        Assert.Contains("RAW-CONTENT-MARKER", handler.ModelBody);
        Assert.Contains("https://api.microsoft.ai/.default", credential.Scopes);
        Assert.Contains("https://cognitiveservices.azure.com/.default", credential.Scopes);
        Assert.Equal(1, handler.NewsCalls);
        Assert.Equal(1, handler.ModelCalls);
        using var request = JsonDocument.Parse(handler.NewsBody!);
        Assert.Equal("GB", request.RootElement.GetProperty("region").GetString());
        Assert.Equal("passage", request.RootElement.GetProperty("contentFormat").GetString());
        Assert.False(request.RootElement.TryGetProperty("freshness", out _));
        Assert.False(request.RootElement.TryGetProperty("stock", out _));
        using var model = JsonDocument.Parse(handler.ModelBody!);
        Assert.False(model.RootElement.TryGetProperty("tools", out _));
        var format = model.RootElement.GetProperty("response_format");
        Assert.Equal("json_schema", format.GetProperty("type").GetString());
        var schema = format.GetProperty("json_schema");
        Assert.True(schema.GetProperty("strict").GetBoolean());
        var itemSchema = schema.GetProperty("schema").GetProperty("properties").GetProperty("items").GetProperty("items");
        Assert.Equal(4, itemSchema.GetProperty("required").GetArrayLength());
        Assert.Equal("n1", itemSchema.GetProperty("properties").GetProperty("sourceId").GetProperty("enum")[0].GetString());
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task CrawlingNowDoesNotTurnUndatedOrOldNewsIntoRecentNews(bool missingDate, bool old)
    {
        var handler = new Handler { MissingDate = missingDate, Old = old };
        var result = await Service(handler).CreateAsync(new("cyber", 7), CancellationToken.None);
        Assert.Empty(result.Items);
        Assert.Equal(missingDate ? 1 : 0, result.UndatedExcluded);
        Assert.Equal(old ? 1 : 0, result.OlderExcluded);
        Assert.Equal(0, handler.ModelCalls);
        Assert.Contains("not assurance", result.Notice);
    }

    [Fact]
    public async Task UnknownCitationsAndLongCopiedPassagesAreRejected()
    {
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            Service(new Handler { UnknownCitation = true }).CreateAsync(new("cyber", 7), CancellationToken.None));
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            Service(new Handler { CopyPassage = true }).CreateAsync(new("cyber", 7), CancellationToken.None));
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            Service(new Handler { FragmentedCopy = true }).CreateAsync(new("cyber", 7), CancellationToken.None));
    }

    [Fact]
    public async Task UnsafeSourcesAreExplicitlyCountedAndNeverNavigatedOrSentToModel()
    {
        var handler = new Handler { UnsafeUrl = true };
        var result = await Service(handler).CreateAsync(new("cyber", 7), CancellationToken.None);
        Assert.Empty(result.Items);
        Assert.Equal(1, result.OtherExcluded);
        Assert.Equal(0, handler.ModelCalls);
    }

    [Fact]
    public async Task NoRawContentCacheAndAtMostFivePresetSearchesPerBriefing()
    {
        var handler = new Handler();
        var service = Service(handler);
        await service.CreateAsync(new("all", 7), CancellationToken.None);
        Assert.Equal(5, handler.NewsCalls);
        Assert.Equal(1, handler.ModelCalls);
        await service.CreateAsync(new("all", 7), CancellationToken.None);
        Assert.Equal(10, handler.NewsCalls);
        Assert.Equal(2, handler.ModelCalls);
    }

    [Fact]
    public async Task PrivateFreeTextQueriesAndProviderFailureDoNotProduceFallbackNews()
    {
        var handler = new Handler();
        await Assert.ThrowsAsync<ArgumentException>(() =>
            Service(handler).CreateAsync(new("private-case-information", 7), CancellationToken.None));
        Assert.Equal(0, handler.NewsCalls);
        await Assert.ThrowsAsync<HttpRequestException>(() =>
            Service(new Handler { FailProvider = true }).CreateAsync(new("cyber", 7), CancellationToken.None));
    }

    [Fact]
    public async Task RequiredCitationTelemetryUsesDocumentedPingWithoutBearerAndPreservesClickRedirect()
    {
        var handler = new Handler { Instrumented = true };
        var result = await Service(handler).CreateAsync(new("cyber", 7), CancellationToken.None);
        Assert.Equal(1, handler.Pings);
        Assert.Null(result.Items[0].Source.ClickPingUrl);
        Assert.Equal("https://www.bing.com/ck?id=synthetic-referral", result.Items[0].Source.NavigationUrl);
    }

    [Fact]
    public async Task InvalidProviderShapeAndUntrustedOrFailedCitationPingsCannotClaimSuccess()
    {
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            Service(new Handler { MissingCollection = true }).CreateAsync(new("cyber", 7), CancellationToken.None));
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            Service(new Handler { Instrumented = true, UnsafePing = true }).CreateAsync(new("cyber", 7), CancellationToken.None));
        await Assert.ThrowsAsync<HttpRequestException>(() =>
            Service(new Handler { Instrumented = true, FailPing = true }).CreateAsync(new("cyber", 7), CancellationToken.None));
    }

    [Fact]
    public async Task CompleteParaphrasesHavePresentationHeadroomWithoutTruncationOrRemovingHardBounds()
    {
        var paragraph = string.Join(" ", Enumerable.Range(1, 5).Select(i =>
            $"A fictional distribution event {i} may require human review of alternative transport arrangements."));
        Assert.InRange(paragraph.Length, 351, 900);
        var result = await Service(new Handler { Summary = paragraph }).CreateAsync(new("cyber", 7), CancellationToken.None);
        Assert.Equal(paragraph, Assert.Single(result.Items).Summary);
        var error = await Assert.ThrowsAsync<InvalidDataException>(() =>
            Service(new Handler { Summary = new string('s', 901) }).CreateAsync(new("cyber", 7), CancellationToken.None));
        Assert.Contains("summary=901", error.Message);
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            Service(new Handler { Summary = "" }).CreateAsync(new("cyber", 7), CancellationToken.None));
    }

    [Theory]
    [InlineData("https://images.example/matched-story.jpg", true)]
    [InlineData("http://127.0.0.1/private.jpg", false)]
    [InlineData("https://images.internal/private.jpg", false)]
    [InlineData(null, false)]
    public async Task ImagesComeOnlyFromTheCitedArticlesSafeOptionalThumbnail(string? url, bool accepted)
    {
        var result = await Service(new Handler { ThumbnailUrl = url }).CreateAsync(new("cyber", 7), CancellationToken.None);
        Assert.Equal(accepted ? url : null, Assert.Single(result.Items).Source.ThumbnailUrl);
    }

    private static SupplyNewsService Service(Handler handler, Credential? credential = null) =>
        new("TEST-APPID", "https://unit-test.openai.azure.com", "existing-deployment",
            new HttpClient(handler), credential ?? new Credential());
    private sealed class Credential : TokenCredential
    {
        public readonly ConcurrentBag<string> Scopes = [];
        public override AccessToken GetToken(TokenRequestContext requestContext, CancellationToken cancellationToken)
        {
            foreach (var scope in requestContext.Scopes) Scopes.Add(scope);
            return new("unit-test-token", DateTimeOffset.UtcNow.AddMinutes(5));
        }
        public override ValueTask<AccessToken> GetTokenAsync(TokenRequestContext requestContext, CancellationToken cancellationToken) =>
            ValueTask.FromResult(GetToken(requestContext, cancellationToken));
    }
    private sealed class Handler : HttpMessageHandler
    {
        public bool MissingDate { get; init; }
        public bool Old { get; init; }
        public bool UnsafeUrl { get; init; }
        public bool UnknownCitation { get; init; }
        public bool CopyPassage { get; init; }
        public bool FragmentedCopy { get; init; }
        public bool FailProvider { get; init; }
        public bool Instrumented { get; init; }
        public bool MissingCollection { get; init; }
        public bool UnsafePing { get; init; }
        public bool FailPing { get; init; }
        public string? Summary { get; init; }
        public string? ThumbnailUrl { get; init; }
        private int _news, _model, _pings;
        public int NewsCalls => _news;
        public int ModelCalls => _model;
        public int Pings => _pings;
        public string? NewsBody { get; private set; }
        public string? ModelBody { get; private set; }
        private static readonly string RawContent = "RAW-CONTENT-MARKER " +
            string.Join(" ", Enumerable.Range(1, 25).Select(i => $"synthetic-evidence-{i}"));
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var uri = request.RequestUri!;
            if (uri.AbsolutePath == "/api/ping/llmLog")
            {
                Interlocked.Increment(ref _pings);
                Assert.Null(request.Headers.Authorization);
                var decoded = Uri.UnescapeDataString(uri.Query);
                Assert.Contains("\"AppNS\":\"DevEx\"", decoded);
                Assert.Contains("\"K\":\"1000\"", decoded);
                return FailPing ? new(HttpStatusCode.ServiceUnavailable) : Json(new { });
            }
            Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
            if (uri.Host == "api.microsoft.ai")
            {
                Interlocked.Increment(ref _news);
                Assert.Equal("/v3/search/news", uri.AbsolutePath);
                Assert.Contains("APPID=TEST-APPID", uri.Query);
                Assert.False(request.Headers.Contains("x-apikey"));
                NewsBody = await request.Content!.ReadAsStringAsync(ct);
                if (FailProvider) return new(HttpStatusCode.Forbidden) { Content = new StringContent("{}") };
                if (MissingCollection) return Json(new { traceId = "synthetic-trace" });
                return Json(new
                {
                    newsResults = new[] { new
                    {
                        title = "A synthetic article used only for tests", content = RawContent,
                        url = UnsafeUrl ? "http://127.0.0.1/private" : "https://publisher.example/event",
                        source = "Synthetic Publisher", crawledAt = DateTimeOffset.UtcNow.ToString("o"),
                        lastUpdatedAt = MissingDate ? null : DateTimeOffset.UtcNow.AddDays(Old ? -40 : -1).ToString("o"),
                        isAdult = false,
                        thumbnail = ThumbnailUrl is null ? null : new { url = ThumbnailUrl },
                        clickUrl = Instrumented ? "https://www.bing.com/ck?id=synthetic-referral" : null,
                        instrumentationSuffix = Instrumented ? "DevEx,1000" : null
                    } },
                    instrumentationCitationBase = Instrumented
                        ? UnsafePing ? "https://untrusted.invalid/api/ping/llmLog?DATA="
                            : "https://api.microsoft.ai/api/ping/llmLog?IG=test&CID=test&Type=Event.ClientInst&DATA=" : null
                });
            }
            Assert.Equal("unit-test.openai.azure.com", uri.Host);
            Interlocked.Increment(ref _model);
            ModelBody = await request.Content!.ReadAsStringAsync(ct);
            return Json(new
            {
                choices = new[] { new { finish_reason = "stop", message = new
                {
                    content = JsonSerializer.Serialize(new { items = new[] { new
                    {
                        sourceId = UnknownCitation ? "invented" : "n1", heading = "Synthetic logistics update",
                        summary = Summary ?? (CopyPassage ? RawContent[..200] : FragmentedCopy
                            ? $"{RawContent[40..120]} | {RawContent[150..230]} | {RawContent[260..340]}"
                            : "A fictional distribution event was reported."),
                        relevance = "This could affect fulfilment; review the original source."
                    } } })
                } } },
                usage = new { prompt_tokens = 500, completion_tokens = 150 }
            });
        }
        private static HttpResponseMessage Json(object value) =>
            new(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(value), Encoding.UTF8, "application/json") };
    }
}
