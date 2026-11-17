using System.Net;
using System.Text;
using System.Text.Json;
using Azure.Core;
using SupplyGuard.Core;
using Xunit;

namespace SupplyGuard.Core.Tests;

public sealed class AzureOpenAiSupplyChatTests
{
    private static readonly DateTimeOffset AsOf = new(DateTime.UtcNow.Date, TimeSpan.Zero);
    private static readonly DataSourceInfo Source = new("Fabric", "fabric-scenario", "Verified generated data",
        "sg-" + new string('a', 24), new string('b', 64), AsOf, AsOf, "current", "Generated only.");
    private static readonly MedicineAvailabilityInfo Medicine = new("MED-7000",
        new ProductInfo("MED-7000", "Atorvastatin", "20 mg", "tablet", "oral"),
        new StockInfo(150, 10, 15, AsOf),
        new SupplyOutlook("Generated forecast", AsOf,
            Enumerable.Range(1, 156).Select(i => new DemandHistoryWeek(AsOf.AddDays(-7 * (157 - i)), 70 + i, 70, 3)).ToArray(),
            Enumerable.Range(1, 26).Select(i => new SupplyForecastWeek(i, AsOf.AddDays(7 * i), 70, 60, 80, 70, 150, 140, 160)).ToArray(),
            [], 1, "Illustrative receipts, not commitments."));
    private static ChatRequest Question(string text = "What is my stock cover?") =>
        new([new ChatTurn("user", text)], "MED-7000");

    [Fact]
    public async Task ModelInterpretsButServerCalculatesAndCitesVerifiedFacts()
    {
        var handler = new ModelHandler("""{"intent":"cover","medicineId":"MED-7000","horizonWeeks":8}""");
        var answer = await Client(handler).ReplyAsync(Question(), [Medicine], Source, CancellationToken.None);
        Assert.Equal("azureOpenAi", answer.Mode);
        Assert.True(answer.Supported);
        Assert.Contains("150 units / 10 units per day = 15 days", answer.Answer);
        Assert.Equal(Source.ObservedAt, answer.DataAsOf);
        Assert.Contains(Source.ReleaseId!, Assert.Single(answer.Sources).Id);
        Assert.Contains(Source.Sha256!, answer.Sources[0].Detail);
        Assert.Null(SupplyChat.Validate(Question(), ["MED-7000"]));
        Assert.NotNull(SupplyChat.Validate(Question()));
        using var request = JsonDocument.Parse(handler.RequestBody!);
        Assert.Equal(1200, request.RootElement.GetProperty("max_completion_tokens").GetInt32());
        Assert.False(request.RootElement.TryGetProperty("tools", out _));
        Assert.Contains("MED-7000", handler.RequestBody);
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task PortfolioUsesRequestedHorizonAndUnchangedData()
    {
        var forecasts = Medicine.Outlook.Forecast.Select(w => w with { NetStock = w.Week == 2 ? -50 : w.NetStock }).ToArray();
        var medicine = Medicine with { Outlook = Medicine.Outlook with { Forecast = forecasts } };
        var handler = new ModelHandler("""{"intent":"portfolio","medicineId":null,"horizonWeeks":4}""");
        var answer = await Client(handler).ReplyAsync(Question("Anything at risk in the next month?"), [medicine], Source, CancellationToken.None);
        Assert.Contains("within 4 weeks", answer.Answer);
        Assert.Contains("week 2", answer.Answer);
        Assert.Contains("-50", answer.Answer);
        Assert.Null(answer.MedicineId);
        Assert.Equal(-50, medicine.Outlook.Forecast[1].NetStock);
    }

    [Theory]
    [InlineData("delivery", "next planned receipt is 70 units in week 1")]
    [InlineData("demand", "Across 156 historical weeks")]
    [InlineData("drivers", "150 + 70 - 70 = 150")]
    [InlineData("limits", "Illustrative receipts, not commitments.")]
    public async Task SupportedTopicsUsePublishedFactsRatherThanModelProse(string intent, string expected)
    {
        var handler = new ModelHandler(JsonSerializer.Serialize(new { intent, medicineId = "MED-7000", horizonWeeks = 8 }));
        var answer = await Client(handler).ReplyAsync(Question(), [Medicine], Source, CancellationToken.None);
        Assert.True(answer.Supported);
        Assert.Contains(expected, answer.Answer);
        Assert.Contains(Source.Sha256!, Assert.Single(answer.Sources).Detail);
    }

    [Theory]
    [InlineData("""{"intent":"cover","medicineId":"invented","horizonWeeks":8}""")]
    [InlineData("""{"intent":"execute","medicineId":"MED-7000","horizonWeeks":8}""")]
    [InlineData("""{"intent":"portfolio","medicineId":null,"horizonWeeks":99}""")]
    public async Task ModelCannotInventMedicineIdsToolsOrForecastHorizons(string content)
    {
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            Client(new ModelHandler(content)).ReplyAsync(Question(), [Medicine], Source, CancellationToken.None));
    }

    [Fact]
    public async Task UnsupportedClinicalOrWriteQuestionGetsNoActionOrFabricatedAnswer()
    {
        var handler = new ModelHandler("""{"intent":"unsupported","medicineId":null,"horizonWeeks":8}""");
        var answer = await Client(handler).ReplyAsync(Question("Order medicine and recommend a dose"), [Medicine], Source, CancellationToken.None);
        Assert.False(answer.Supported);
        Assert.Empty(answer.Sources);
        Assert.Contains("cannot provide clinical advice", answer.Answer);
    }

    [Fact]
    public async Task FutureUnverifiedOrHypotheticalSourceFailsBeforeModelAndNeverFallsBack()
    {
        var handler = new ModelHandler("""{"intent":"cover","medicineId":"MED-7000","horizonWeeks":8}""");
        foreach (var source in new[]
        {
            Source with { ObservedAt = DateTimeOffset.UtcNow.AddHours(1) },
            Source with { Provider = "Application" },
            Source with { SourceKind = "fabric-what-if" },
            Source with { Sha256 = null }
        })
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                Client(handler).ReplyAsync(Question(), [Medicine], source, CancellationToken.None));
        Assert.Equal(0, handler.Calls);
    }

    [Fact]
    public async Task OldVerifiedSyntheticSnapshotCanBeUsedWithoutChangingItsReportedDate()
    {
        var source = Source with { ObservedAt = AsOf.AddYears(-1), PublishedAt = AsOf.AddYears(-1) };
        var handler = new ModelHandler("""{"intent":"cover","medicineId":"MED-7000","horizonWeeks":8}""");
        var answer = await Client(handler).ReplyAsync(Question(), [Medicine], source, CancellationToken.None);
        Assert.Equal(source.ObservedAt, answer.DataAsOf);
        Assert.Contains("150 units / 10 units per day = 15 days", answer.Answer);
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task ProviderFailureAndTruncatedResponseCannotBecomeReplaySuccess()
    {
        var failed = new ModelHandler("{}") { Status = HttpStatusCode.ServiceUnavailable };
        await Assert.ThrowsAsync<HttpRequestException>(() =>
            Client(failed).ReplyAsync(Question(), [Medicine], Source, CancellationToken.None));
        var truncated = new ModelHandler("""{"intent":"cover","medicineId":"MED-7000","horizonWeeks":8}""") { Finish = "length" };
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            Client(truncated).ReplyAsync(Question(), [Medicine], Source, CancellationToken.None));
    }

    private static AzureOpenAiSupplyChat Client(ModelHandler handler) =>
        new("https://unit-test.openai.azure.com", "existing-deployment", new HttpClient(handler), new Credential());

    private sealed class Credential : TokenCredential
    {
        public override AccessToken GetToken(TokenRequestContext requestContext, CancellationToken cancellationToken) =>
            new("unit-test-token", DateTimeOffset.UtcNow.AddMinutes(5));
        public override ValueTask<AccessToken> GetTokenAsync(TokenRequestContext requestContext, CancellationToken cancellationToken) =>
            ValueTask.FromResult(GetToken(requestContext, cancellationToken));
    }

    private sealed class ModelHandler(string content) : HttpMessageHandler
    {
        public HttpStatusCode Status { get; init; } = HttpStatusCode.OK;
        public string Finish { get; init; } = "stop";
        public int Calls { get; private set; }
        public string? RequestBody { get; private set; }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            Assert.Equal("unit-test.openai.azure.com", request.RequestUri!.Host);
            Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
            RequestBody = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(Status)
            {
                Content = new StringContent(JsonSerializer.Serialize(new
                {
                    choices = new[] { new { finish_reason = Finish, message = new { content } } },
                    usage = new { prompt_tokens = 200, completion_tokens = 20 }
                }), Encoding.UTF8, "application/json")
            };
        }
    }
}
