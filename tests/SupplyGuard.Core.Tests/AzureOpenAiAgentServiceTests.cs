using System.Net;
using System.Text;
using System.Text.Json;
using Azure.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Primitives;
using SupplyGuard.Core;
using Xunit;

namespace SupplyGuard.Core.Tests;

public sealed class AzureOpenAiAgentServiceTests
{
    [Fact]
    public async Task RunsFiveSpecialistsAndRecordsOnlySourcingToolUse()
    {
        var source = SyntheticSourceGenerator.Create("normal-shortage", DateTimeOffset.UtcNow);
        var handler = new SpecialistHandler(source.Suppliers[0].Id, source.Product.Name);
        var service = Service(handler);

        var (output, metrics) = await service.RunAsync(source, CancellationToken.None);

        Assert.Equal(new[] { "Prediction", "Criticality", "Sourcing", "Allocation", "Communication" },
            output.Specialists!.Select(specialist => specialist.Name));
        var specialists = output.Specialists!;
        Assert.All(specialists, specialist => Assert.Equal("Azure OpenAI", specialist.ExecutionMode));
        Assert.All(specialists.Where(specialist => specialist.Name != "Sourcing"),
            specialist => Assert.Empty(specialist.ToolsUsed!));
        Assert.Equal(new[] { "supplier_catalogue", "supplier_list", "supplier_read" },
            specialists[2].ToolsUsed);
        Assert.Equal(6, metrics.ModelCalls);
        Assert.Equal(3, metrics.ToolCalls);
        Assert.Equal(6, handler.Calls);
        Assert.Equal(720, metrics.InputTokens + metrics.OutputTokens);
    }

    [Fact]
    public async Task SourcingCannotCompleteWithoutExecutingAllSupplierEvidenceTools()
    {
        var source = SyntheticSourceGenerator.Create("normal-shortage", DateTimeOffset.UtcNow);
        var handler = new SpecialistHandler(source.Suppliers[0].Id, source.Product.Name, omitSourcingTools: true);

        var error = await Assert.ThrowsAsync<InvalidDataException>(() =>
            Service(handler).RunAsync(source, CancellationToken.None));

        Assert.Contains("supplier_catalogue", error.Message);
        Assert.Equal(3, handler.Calls);
    }

    [Fact]
    public async Task SourcingCanReportAnEmptyCatalogueWithoutReadingANonexistentSupplier()
    {
        var source = SyntheticSourceGenerator.Create("normal-shortage", DateTimeOffset.UtcNow) with { Suppliers = [] };
        var handler = new SpecialistHandler("", source.Product.Name, omitSupplierRead: true);

        var (output, metrics) = await Service(handler).RunAsync(source, CancellationToken.None);

        Assert.Equal(new[] { "supplier_catalogue", "supplier_list" }, output.Specialists![2].ToolsUsed);
        Assert.Equal(2, metrics.ToolCalls);
        Assert.Empty(output.Candidates);
        Assert.All(output.Allocation, region => Assert.Equal(0, region.Allocated));
    }

    [Fact]
    public async Task ValidationRejectsToolActivityAttributedToAnotherSpecialist()
    {
        var source = SyntheticSourceGenerator.Create("normal-shortage", DateTimeOffset.UtcNow);
        var (output, _) = await Service(new SpecialistHandler(source.Suppliers[0].Id, source.Product.Name))
            .RunAsync(source, CancellationToken.None);
        var specialists = output.Specialists!.ToArray();
        specialists[0] = specialists[0] with { ToolsUsed = ["supplier_list"], Metrics = specialists[0].Metrics! with { ToolCalls = 1 } };

        var error = Assert.Throws<InvalidDataException>(() =>
            SupplyRules.ValidateOutput(output with { Specialists = specialists }, source));
        Assert.Contains("only authorised for the sourcing specialist", error.Message);
    }

    [Theory]
    [InlineData("length")]
    [InlineData("content_filter")]
    [InlineData("tool_calls")]
    public async Task RejectsIncompleteModelResponses(string finishReason)
    {
        var source = SyntheticSourceGenerator.Create("normal-shortage", DateTimeOffset.UtcNow);
        var handler = new IncompleteResponseHandler(finishReason);

        var error = await Assert.ThrowsAsync<InvalidDataException>(() =>
            Service(handler).RunAsync(source, CancellationToken.None));

        Assert.Contains("Prediction specialist", error.Message);
        Assert.Equal(1, handler.Calls);
    }

    private static AzureOpenAiAgentService Service(HttpMessageHandler handler)
    {
        var configuration = new TestConfiguration(new Dictionary<string, string?>
        {
            ["AzureOpenAI:Endpoint"] = "https://unit-test.openai.azure.com",
            ["AzureOpenAI:Deployment"] = "assessment-model"
        });
        return new AzureOpenAiAgentService(configuration, new HttpClient(handler), new Credential());
    }

    private sealed class TestConfiguration(Dictionary<string, string?> values) : IConfiguration
    {
        public string? this[string key] { get => values.GetValueOrDefault(key); set => values[key] = value; }
        public IEnumerable<IConfigurationSection> GetChildren() => [];
        public IChangeToken GetReloadToken() => new CancellationChangeToken(CancellationToken.None);
        public IConfigurationSection GetSection(string key) => new TestSection(key, this);
    }

    private sealed class TestSection(string path, TestConfiguration root) : IConfigurationSection
    {
        public string Key => path[(path.LastIndexOf(':') + 1)..];
        public string Path => path;
        public string? Value { get => root[path]; set => root[path] = value; }
        public string? this[string key] { get => root[$"{path}:{key}"]; set => root[$"{path}:{key}"] = value; }
        public IEnumerable<IConfigurationSection> GetChildren() => [];
        public IChangeToken GetReloadToken() => new CancellationChangeToken(CancellationToken.None);
        public IConfigurationSection GetSection(string key) => new TestSection($"{path}:{key}", root);
    }

    private sealed class Credential : TokenCredential
    {
        public override AccessToken GetToken(TokenRequestContext requestContext, CancellationToken cancellationToken) =>
            new("unit-test-token", DateTimeOffset.UtcNow.AddMinutes(5));
        public override ValueTask<AccessToken> GetTokenAsync(TokenRequestContext requestContext, CancellationToken cancellationToken) =>
            ValueTask.FromResult(GetToken(requestContext, cancellationToken));
    }

    private sealed class IncompleteResponseHandler(string finishReason) : HttpMessageHandler
    {
        public int Calls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            var body = JsonSerializer.Serialize(new
            {
                choices = new[] { new { finish_reason = finishReason, message = new { content = """{"summary":"Incomplete."}""", tool_calls = (object?)null } } },
                usage = new { prompt_tokens = 100, completion_tokens = 20 }
            });
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            });
        }
    }

    private sealed class SpecialistHandler(string supplierId, string productName, bool omitSourcingTools = false,
        bool omitSupplierRead = false) : HttpMessageHandler
    {
        private readonly string[] _summaries =
        [
            """{"summary":"Forecast risk summary."}""",
            """{"summary":"Operational criticality summary."}""",
            """{"summary":"Supplier evidence summary."}""",
            """{"summary":"Allocation summary."}""",
            JsonSerializer.Serialize(new
            {
                english = $"{productName} requires review.",
                norwegian = $"{productName} krever gjennomgang.",
                summary = "Bilingual draft summary."
            })
        ];
        public int Calls { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
            Assert.Equal("unit-test.openai.azure.com", request.RequestUri!.Host);
            using var payload = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken));
            if (Calls is 0 or 1 or 4 or 5)
            {
                Assert.False(payload.RootElement.TryGetProperty("tools", out _));
                Assert.False(payload.RootElement.TryGetProperty("tool_choice", out _));
            }
            else
            {
                Assert.True(payload.RootElement.TryGetProperty("tools", out _));
                Assert.Equal("auto", payload.RootElement.GetProperty("tool_choice").GetString());
            }
            var response = Calls switch
            {
                2 when !omitSourcingTools => ToolResponse(supplierId, !omitSupplierRead),
                2 => JsonResponse("""{"summary":"No tool evidence."}"""),
                3 when !omitSourcingTools => JsonResponse(_summaries[2]),
                3 => throw new InvalidOperationException("The sourcing run should already have failed."),
                0 => JsonResponse(_summaries[0]),
                1 => JsonResponse(_summaries[1]),
                4 => JsonResponse(_summaries[3]),
                5 => JsonResponse(_summaries[4]),
                _ => throw new InvalidOperationException($"Unexpected model call {Calls}.")
            };
            Calls++;
            return response;
        }

        private static HttpResponseMessage JsonResponse(string content) => new(HttpStatusCode.OK)
        {
            Content = new StringContent(JsonSerializer.Serialize(new
            {
                choices = new[] { new { finish_reason = "stop", message = new { content, tool_calls = (object?)null } } },
                usage = new { prompt_tokens = 100, completion_tokens = 20 }
            }), Encoding.UTF8, "application/json")
        };

        private static HttpResponseMessage ToolResponse(string id, bool includeRead)
        {
            var calls = new List<object>
            {
                new { id = "call-catalogue", type = "function", function = new { name = "supplier_catalogue", arguments = "{}" } },
                new { id = "call-list", type = "function", function = new { name = "supplier_list", arguments = "{}" } }
            };
            if (includeRead)
                calls.Add(new { id = "call-read", type = "function", function = new { name = "supplier_read", arguments = JsonSerializer.Serialize(new { supplierId = id }) } });
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(JsonSerializer.Serialize(new
                {
                    choices = new[]
                    {
                        new
                        {
                            finish_reason = "tool_calls",
                            message = new
                            {
                                content = (string?)null,
                                tool_calls = calls
                            }
                        }
                    },
                    usage = new { prompt_tokens = 100, completion_tokens = 20 }
                }), Encoding.UTF8, "application/json")
            };
        }
    }
}
