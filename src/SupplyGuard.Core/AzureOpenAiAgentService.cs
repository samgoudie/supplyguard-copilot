using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Azure.Core;
using Azure.Identity;
using Microsoft.Extensions.Configuration;

namespace SupplyGuard.Core;

public interface IAgentService
{
    Task<(AgentOutput Output, MetricsInfo Metrics)> RunAsync(SourceRelease source, CancellationToken ct);
    Task<bool> IsReadyAsync(CancellationToken ct);
}

public sealed class AzureOpenAiAgentService(IConfiguration configuration, HttpClient httpClient) : IAgentService
{
    private readonly DefaultAzureCredential _credential = new();
    private const int MaxTokens = 16000;
    private const int MaxRounds = 6;
    private const int MaxToolCalls = 12;
    private readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    public async Task<(AgentOutput Output, MetricsInfo Metrics)> RunAsync(SourceRelease source, CancellationToken ct)
    {
        var endpoint = configuration["AzureOpenAI:Endpoint"]?.TrimEnd('/');
        var deployment = configuration["AzureOpenAI:Deployment"];
        var apiVersion = configuration["AzureOpenAI:ApiVersion"] ?? "2024-10-21";
        if (string.IsNullOrWhiteSpace(endpoint) || string.IsNullOrWhiteSpace(deployment))
            throw new InvalidOperationException("Live profile requires AzureOpenAI:Endpoint and AzureOpenAI:Deployment; replay is never substituted.");
        using var budget = CancellationTokenSource.CreateLinkedTokenSource(ct);
        budget.CancelAfter(TimeSpan.FromSeconds(90));
        var watch = Stopwatch.StartNew();
        var messages = new List<object>
        {
            new { role = "system", content = "You are a supply continuity analyst. Only report facts returned by supplier tools. Never infer stock, make purchases, or claim clinical outcomes. Select suppliers using the tools and exclude stale/incompatible stock. Do not include reasoning or chain-of-thought. Return exactly one JSON object with fields: forecast {daysUntilStockout:number,risk:'low'|'moderate'|'high',method:string}; criticality {score:number,level:string,factors:string[]}; candidates [{id,supplier,productCode,strength,formulation,route,availableUnits,leadDays,observedAt,eligible,reason}]; allocation [{region,demand,allocated}]; communication {english,norwegian}; summary:string; toolsUsed:string[]. Copy all stock/source facts exactly. Forecast daysUntilStockout must equal ceiling(onHand/dailyDemand), risk is high<=3 days, moderate<=7, else low, method is 'Deterministic inventory balance'. Criticality uses essentiality 4 and synthetic rules: base 40, +30 if cover<=3, else +20 if cover<=7, +5 per affected region, cap 100; levels critical>=80, high>=55, moderate>=30, else low. Allocation must conserve eligible units and regional demands." },
            new { role = "user", content = JsonSerializer.Serialize(new { product = source.Product, stock = source.Stock, regions = source.RegionalDemand, instructions = "Call supplier_catalogue, supplier_list, and supplier_read for each selected supplier. Use results to determine eligibility. Each communication draft must contain the exact product.name string without translating it, including in Norwegian Bokmål. Each draft must be nonempty and at most 2000 characters; summary at most 1000 characters. Use only source-grounded facts. toolsUsed contains only supplier_catalogue, supplier_list or supplier_read." }, _json) }
        };
        var executedTools = new HashSet<string>(StringComparer.Ordinal);
        var inputTokens = 0; var outputTokens = 0; var calls = 0; var toolCalls = 0;
        for (var round = 0; round < MaxRounds; round++)
        {
            budget.Token.ThrowIfCancellationRequested();
            if (inputTokens + outputTokens >= MaxTokens) throw new InvalidOperationException("Model token budget exhausted.");
            var token = await _credential.GetTokenAsync(new TokenRequestContext(["https://cognitiveservices.azure.com/.default"]), budget.Token);
            using var request = new HttpRequestMessage(HttpMethod.Post, $"{endpoint}/openai/deployments/{Uri.EscapeDataString(deployment)}/chat/completions?api-version={Uri.EscapeDataString(apiVersion)}");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
            request.Content = new StringContent(JsonSerializer.Serialize(new
            {
                messages, max_completion_tokens = Math.Min(3000, MaxTokens - inputTokens - outputTokens), reasoning_effort = "low",
                tools = ToolSchemas, tool_choice = "auto", response_format = new { type = "json_object" }
            }), Encoding.UTF8, "application/json");
            using var response = await httpClient.SendAsync(request, budget.Token);
            var body = await response.Content.ReadAsStringAsync(budget.Token);
            if (!response.IsSuccessStatusCode) throw new HttpRequestException($"Azure OpenAI returned {(int)response.StatusCode}: {body[..Math.Min(300, body.Length)]}");
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;
            calls++;
            if (!root.TryGetProperty("usage", out var usage))
                throw new InvalidDataException("Azure OpenAI omitted usage counters; bounded token telemetry cannot be assured.");
            inputTokens += usage.GetProperty("prompt_tokens").GetInt32();
            outputTokens += usage.GetProperty("completion_tokens").GetInt32();
            if (inputTokens + outputTokens > MaxTokens) throw new InvalidOperationException("Model token budget exceeded.");
            var message = root.GetProperty("choices")[0].GetProperty("message");
            if (message.TryGetProperty("tool_calls", out var tools) && tools.GetArrayLength() > 0)
            {
                if (toolCalls + tools.GetArrayLength() > MaxToolCalls)
                    throw new InvalidOperationException("Model tool-call budget exhausted.");
                messages.Add(message.Clone());
                foreach (var tool in tools.EnumerateArray())
                {
                    var function = tool.GetProperty("function");
                    var name = function.GetProperty("name").GetString()!;
                    using var args = JsonDocument.Parse(function.GetProperty("arguments").GetString() ?? "{}");
                    var result = ExecuteTool(name, args.RootElement, source);
                    executedTools.Add(name);
                    messages.Add(new { role = "tool", tool_call_id = tool.GetProperty("id").GetString(), content = JsonSerializer.Serialize(result, _json) });
                    toolCalls++;
                }
                continue;
            }
            var content = message.GetProperty("content").GetString() ?? throw new InvalidDataException("Model returned no structured output.");
            AgentOutput output;
            try { output = JsonSerializer.Deserialize<AgentOutput>(content, _json) ?? throw new JsonException(); }
            catch (JsonException ex) { throw new InvalidDataException("Model response did not match the required output schema.", ex); }
            output = output with { ToolsUsed = executedTools.Order(StringComparer.Ordinal).ToArray() };
            SupplyRules.ValidateOutput(output, source);
            watch.Stop();
            return (output, new MetricsInfo(inputTokens, outputTokens, watch.ElapsedMilliseconds, calls, toolCalls));
        }
        throw new InvalidOperationException("Model tool-loop round budget exhausted.");
    }

    public async Task<bool> IsReadyAsync(CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(configuration["AzureOpenAI:Endpoint"]) ||
            string.IsNullOrWhiteSpace(configuration["AzureOpenAI:Deployment"])) return false;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));
        await _credential.GetTokenAsync(new TokenRequestContext(["https://cognitiveservices.azure.com/.default"]), timeout.Token);
        return true;
    }

    private static readonly object[] ToolSchemas =
    [
        new { type = "function", function = new { name = "supplier_catalogue", description = "Return source release and catalogue index.", parameters = new { type = "object", properties = new { }, additionalProperties = false } } },
        new { type = "function", function = new { name = "supplier_list", description = "List supplier records in the source release.", parameters = new { type = "object", properties = new { }, additionalProperties = false } } },
        new { type = "function", function = new { name = "supplier_read", description = "Read a supplier record by id.", parameters = new { type = "object", properties = new { supplierId = new { type = "string" } }, required = new[] { "supplierId" }, additionalProperties = false } } }
    ];

    private static object ExecuteTool(string name, JsonElement args, SourceRelease source) => name switch
    {
        "supplier_catalogue" => CatalogueFacts(source),
        "supplier_list" => source.Suppliers.Select(s => new { s.Id, s.Supplier, s.ProductCode, s.Strength, s.Formulation, s.Route, s.AvailableUnits, s.LeadDays, s.ObservedAt }).ToArray(),
        "supplier_read" => source.Suppliers.FirstOrDefault(s => s.Id == args.GetProperty("supplierId").GetString()) is { } supplier
            ? new { supplier.Id, supplier.Supplier, supplier.ProductCode, supplier.Strength, supplier.Formulation, supplier.Route, supplier.AvailableUnits, supplier.LeadDays, supplier.ObservedAt, sourceHash = source.Hash }
            : throw new InvalidOperationException("Unknown supplier id."),
        _ => throw new InvalidOperationException("Unsupported supplier tool.")
    };

    private static object CatalogueFacts(SourceRelease source)
    {
        var days = (int)Math.Ceiling(source.Stock.OnHand / source.Stock.DailyDemand);
        var candidates = SupplyRules.AssessCandidates(source.Product, source.Suppliers,
            DateTimeOffset.UtcNow, TimeSpan.FromHours(24));
        return new
        {
            releaseId = source.ReleaseId, releaseHash = source.Hash, publishedAt = source.PublishedAt,
            source = "Synthetic catalogue",
            instructions = "Copy forecast, criticality, candidates and allocation exactly. These are deterministic policy results; draft only the communication and summary.",
            forecast = new ForecastInfo(days, days <= 3 ? "high" : days <= 7 ? "moderate" : "low", "Deterministic inventory balance"),
            criticality = SupplyRules.ScoreCriticality(source.Stock.DaysCover, 4, source.RegionalDemand.Count),
            candidates,
            allocation = SupplyRules.Allocate(source.RegionalDemand.Select(x => (x.Region, x.Demand)).ToArray(),
                candidates.Where(x => x.Eligible).Sum(x => x.AvailableUnits))
        };
    }
}
