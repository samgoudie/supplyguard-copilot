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

public sealed class AzureOpenAiAgentService : IAgentService
{
    private const int MaxTokens = 16000;
    private const int MaxRounds = 10;
    private const int MaxToolCalls = 12;
    private readonly IConfiguration _configuration;
    private readonly HttpClient _httpClient;
    private readonly TokenCredential _credential;
    private readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };
    private readonly JsonSerializerOptions _requestJson = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public AzureOpenAiAgentService(IConfiguration configuration, HttpClient httpClient, TokenCredential? credential = null)
    {
        _configuration = configuration;
        _httpClient = httpClient;
        _credential = credential ?? new DefaultAzureCredential();
    }

    public async Task<(AgentOutput Output, MetricsInfo Metrics)> RunAsync(SourceRelease source, CancellationToken ct)
    {
        var endpoint = _configuration["AzureOpenAI:Endpoint"]?.TrimEnd('/');
        var deployment = _configuration["AzureOpenAI:Deployment"];
        var apiVersion = _configuration["AzureOpenAI:ApiVersion"] ?? "2024-10-21";
        if (string.IsNullOrWhiteSpace(endpoint) || string.IsNullOrWhiteSpace(deployment))
            throw new InvalidOperationException("Live profile requires AzureOpenAI:Endpoint and AzureOpenAI:Deployment; replay is never substituted.");

        using var budget = CancellationTokenSource.CreateLinkedTokenSource(ct);
        budget.CancelAfter(TimeSpan.FromSeconds(90));
        var watch = Stopwatch.StartNew();
        var totals = new RunTotals();

        var forecast = SupplyRules.ProjectForecast(source);
        var criticality = SupplyRules.ScoreCriticality(source.Stock.DaysCover, 4, source.RegionalDemand.Count);
        var candidates = SupplyRules.AssessCandidates(source.Product, source.Suppliers,
            SupplyRules.EvidenceTime(source.Scenario, source.Stock.ObservedAt, DateTimeOffset.UtcNow), TimeSpan.FromHours(24));
        var allocation = SupplyRules.Allocate(source.RegionalDemand.Select(x => (x.Region, x.Demand)).ToArray(),
            candidates.Where(x => x.Eligible).Sum(x => x.AvailableUnits));
        var catalogueFacts = CatalogueFacts(source, forecast, criticality, candidates, allocation);
        var evidence = new { source.ReleaseId, source.Hash, source.PublishedAt, source.Product, source.Stock,
            source.RegionalDemand, forecast, criticality, candidates, allocation,
            limitations = "Synthetic evidence only. Forecast and criticality arithmetic, candidate compatibility, freshness and allocation conservation are deterministic code results." };

        var firstGap = source.Outlook?.Forecast.FirstOrDefault(week => week.NetStock <= 0);
        var prediction = await RunTextSpecialistAsync("Prediction",
            "In two short plain-English sentences, explain whether the supplied synthetic forecast projects a supply gap and when. If provided, use the week-ending date, not an exact stockout date. Explain that planned deliveries are assumptions. Do not recalculate or invent facts. Return JSON with one non-empty summary string of at most 900 characters.",
            new { evidence, firstGap = firstGap is null ? null : new { firstGap.WeekEnding, firstGap.NetStock }, coverageWeeks = source.Outlook?.Forecast.Count },
            endpoint, deployment, apiVersion, totals, budget.Token, []);

        var criticalityRun = await RunTextSpecialistAsync("Criticality",
            "Review the supplied deterministic operational score and factors. Explain what they mean and which clinical information is absent. Do not change the score, infer patient impact, recommend treatment, or call this a clinical assessment. Return JSON with one non-empty summary string of at most 900 characters.",
            new { evidence, task = "Interpret the synthetic operational score and explicitly identify its limits." },
            endpoint, deployment, apiVersion, totals, budget.Token, []);

        var sourcing = await RunSourcingSpecialistAsync(source, catalogueFacts, evidence,
            endpoint, deployment, apiVersion, totals, budget.Token);

        var allocationRun = await RunTextSpecialistAsync("Allocation",
            "Review the deterministic regional allocation supplied. Explain coverage and any unallocated demand using only those values. Do not alter quantities, invent a fairness policy, or dispatch anything. State this is an illustrative plan requiring authorised review. Return JSON with one non-empty summary string of at most 900 characters.",
            new { evidence, task = "Explain the supplied allocation and its limitations." },
            endpoint, deployment, apiVersion, totals, budget.Token, []);

        var communication = await RunCommunicationSpecialistAsync(source, evidence, sourcing.Summary,
            endpoint, deployment, apiVersion, totals, budget.Token);

        var specialists = new[]
        {
            prediction.ToInfo("Prediction", deployment),
            criticalityRun.ToInfo("Criticality", deployment),
            sourcing.ToInfo("Sourcing", deployment),
            allocationRun.ToInfo("Allocation", deployment),
            communication.ToInfo("Communication", deployment)
        };
        var toolsUsed = specialists.SelectMany(x => x.ToolsUsed ?? []).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
        var output = new AgentOutput(forecast, criticality, candidates, allocation,
            communication.Communication!, communication.Summary, toolsUsed, specialists);
        SupplyRules.ValidateOutput(output, source);
        watch.Stop();
        return (output, new MetricsInfo(totals.InputTokens, totals.OutputTokens, watch.ElapsedMilliseconds,
            totals.ModelCalls, totals.ToolCalls));
    }

    public async Task<bool> IsReadyAsync(CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(_configuration["AzureOpenAI:Endpoint"]) ||
            string.IsNullOrWhiteSpace(_configuration["AzureOpenAI:Deployment"])) return false;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));
        await _credential.GetTokenAsync(new TokenRequestContext(["https://cognitiveservices.azure.com/.default"]), timeout.Token);
        return true;
    }

    private async Task<SpecialistRun> RunTextSpecialistAsync(string name, string instructions, object facts,
        string endpoint, string deployment, string apiVersion, RunTotals totals, CancellationToken ct,
        object[] tools)
    {
        var watch = Stopwatch.StartNew();
        var result = await CompleteAsync(name, instructions, facts, endpoint, deployment, apiVersion,
            totals, ct, tools, allowTools: tools.Length > 0, source: null);
        var summary = ReadTextResult(result.Content);
        watch.Stop();
        return new SpecialistRun(summary, null, [], result.ModelCalls, result.InputTokens,
            result.OutputTokens, result.ToolCalls, watch.ElapsedMilliseconds);
    }

    private async Task<SpecialistRun> RunSourcingSpecialistAsync(SourceRelease source, object catalogueFacts, object evidence,
        string endpoint, string deployment, string apiVersion, RunTotals totals, CancellationToken ct)
    {
        var watch = Stopwatch.StartNew();
        var instructions = """
            You are the Alternative Sourcing specialist. Independently inspect the supplied synthetic supplier records.
            Use supplier_catalogue and supplier_list, then supplier_read for supplier IDs that could be relevant.
            You may revise your selection after reading records. Only report suppliers returned by tools; do not
            infer therapeutic equivalence, contact suppliers, make purchases or change the deterministic eligibility
            results. Explicitly say if no eligible supplier is available. Return JSON with one non-empty summary
            string of at most 900 characters.
            """;
        var facts = new { evidence, catalogue = catalogueFacts, task = "Find evidence for compatible, fresh supplier stock." };
        var result = await CompleteAsync("Sourcing", instructions, facts, endpoint, deployment, apiVersion,
            totals, ct, ToolSchemas, allowTools: true, source);
        foreach (var requiredTool in new[] { "supplier_catalogue", "supplier_list" })
            if (!result.ToolsUsed.Contains(requiredTool, StringComparer.Ordinal))
                throw new InvalidDataException($"Sourcing specialist did not execute required tool {requiredTool}.");
        var summary = ReadTextResult(result.Content);
        watch.Stop();
        return new SpecialistRun(summary, null, result.ToolsUsed, result.ModelCalls,
            result.InputTokens, result.OutputTokens, result.ToolCalls, watch.ElapsedMilliseconds);
    }

    private async Task<SpecialistRun> RunCommunicationSpecialistAsync(SourceRelease source, object evidence,
        string sourcingSummary, string endpoint, string deployment, string apiVersion, RunTotals totals, CancellationToken ct)
    {
        var watch = Stopwatch.StartNew();
        var instructions = """
            Draft concise English and Norwegian Bokmål internal review notes using only the supplied synthetic evidence.
            Preserve the exact product name in both languages. These are drafts for clinical and communications review,
            not advice or notices to send. Do not add unsupported stock claims, actions, recipients or treatment advice.
            Return JSON with non-empty fields english and norwegian, each at most 2000 characters, and summary at most
            900 characters.
            """;
        var facts = new { evidence, sourcingSummary, task = "Prepare two clearly provisional source-grounded drafts." };
        var result = await CompleteAsync("Communication", instructions, facts, endpoint, deployment, apiVersion,
            totals, ct, [], allowTools: false, source);
        CommunicationResult content;
        try { content = JsonSerializer.Deserialize<CommunicationResult>(result.Content, _json) ?? throw new JsonException(); }
        catch (JsonException ex) { throw new InvalidDataException("Communication specialist response did not match its required schema.", ex); }
        if (string.IsNullOrWhiteSpace(content.English) || content.English.Length > 2000 ||
            string.IsNullOrWhiteSpace(content.Norwegian) || content.Norwegian.Length > 2000 ||
            string.IsNullOrWhiteSpace(content.Summary) || content.Summary.Length > 900)
            throw new InvalidDataException("Communication specialist returned missing or oversized draft text.");
        if (!content.English.Contains(source.Product.Name, StringComparison.OrdinalIgnoreCase) ||
            !content.Norwegian.Contains(source.Product.Name, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Communication drafts must preserve the exact source product name in both languages.");
        watch.Stop();
        return new SpecialistRun(content.Summary, new CommunicationInfo(content.English, content.Norwegian), [],
            result.ModelCalls, result.InputTokens, result.OutputTokens, result.ToolCalls, watch.ElapsedMilliseconds);
    }

    private async Task<CompletionResult> CompleteAsync(string specialist, string instructions, object facts,
        string endpoint, string deployment, string apiVersion, RunTotals totals, CancellationToken ct,
        object[] tools, bool allowTools, SourceRelease? source)
    {
        var firstCall = totals.ModelCalls;
        var firstInputToken = totals.InputTokens;
        var firstOutputToken = totals.OutputTokens;
        var firstToolCall = totals.ToolCalls;
        var messages = new List<object>
        {
            new { role = "system", content = instructions },
            new { role = "user", content = JsonSerializer.Serialize(facts, _json) }
        };
        var executedTools = new HashSet<string>(StringComparer.Ordinal);
        while (true)
        {
            ct.ThrowIfCancellationRequested();
            if (totals.InputTokens + totals.OutputTokens >= MaxTokens)
                throw new InvalidOperationException("Investigation model token budget exhausted.");
            if (totals.ModelCalls >= MaxRounds)
                throw new InvalidOperationException("Investigation model-call budget exhausted.");
            var token = await _credential.GetTokenAsync(new TokenRequestContext(["https://cognitiveservices.azure.com/.default"]), ct);
            using var request = new HttpRequestMessage(HttpMethod.Post,
                $"{endpoint}/openai/deployments/{Uri.EscapeDataString(deployment)}/chat/completions?api-version={Uri.EscapeDataString(apiVersion)}");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
            request.Content = new StringContent(JsonSerializer.Serialize(new
            {
                messages,
                max_completion_tokens = Math.Min(2500, MaxTokens - totals.InputTokens - totals.OutputTokens),
                reasoning_effort = "low",
                tools = tools.Length == 0 ? null : tools,
                tool_choice = allowTools ? "auto" : null,
                response_format = new { type = "json_object" }
            }, _requestJson), Encoding.UTF8, "application/json");
            using var response = await _httpClient.SendAsync(request, ct);
            var body = await response.Content.ReadAsStringAsync(ct);
            if (!response.IsSuccessStatusCode)
                throw new HttpRequestException($"Azure OpenAI {specialist} specialist returned HTTP {(int)response.StatusCode}: {body[..Math.Min(300, body.Length)]}");
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;
            totals.ModelCalls++;
            if (!root.TryGetProperty("usage", out var usage))
                throw new InvalidDataException($"Azure OpenAI omitted usage counters for {specialist}; bounded token telemetry cannot be assured.");
            var inputTokens = usage.GetProperty("prompt_tokens").GetInt32();
            var outputTokens = usage.GetProperty("completion_tokens").GetInt32();
            if (inputTokens < 0 || outputTokens < 0)
                throw new InvalidDataException($"Azure OpenAI returned invalid token counters for {specialist}.");
            totals.InputTokens += inputTokens;
            totals.OutputTokens += outputTokens;
            if (totals.InputTokens + totals.OutputTokens > MaxTokens)
                throw new InvalidOperationException("Investigation model token budget exceeded.");
            var choice = root.GetProperty("choices")[0];
            var finishReason = choice.GetProperty("finish_reason").GetString();
            if (finishReason is not ("stop" or "tool_calls"))
                throw new InvalidDataException($"Azure OpenAI {specialist} specialist did not complete (finish reason: {finishReason ?? "missing"}).");
            var message = choice.GetProperty("message");
            var hasToolCalls = message.TryGetProperty("tool_calls", out var calls) &&
                calls.ValueKind != JsonValueKind.Null && calls.ValueKind != JsonValueKind.Undefined;
            if (hasToolCalls && calls.ValueKind != JsonValueKind.Array)
                throw new InvalidDataException($"Azure OpenAI {specialist} specialist returned invalid tool calls.");
            hasToolCalls = hasToolCalls && calls.GetArrayLength() > 0;
            if ((finishReason == "tool_calls") != hasToolCalls)
                throw new InvalidDataException($"Azure OpenAI {specialist} specialist returned inconsistent tool-call completion.");
            if (hasToolCalls)
            {
                if (!allowTools || totals.ToolCalls + calls.GetArrayLength() > MaxToolCalls)
                    throw new InvalidOperationException("Investigation tool-call budget exhausted or tool use was not authorised.");
                messages.Add(message.Clone());
                foreach (var call in calls.EnumerateArray())
                {
                    var function = call.GetProperty("function");
                    var name = function.GetProperty("name").GetString()!;
                    using var arguments = JsonDocument.Parse(function.GetProperty("arguments").GetString() ?? "{}");
                    var result = ExecuteTool(name, arguments.RootElement,
                        source ?? throw new InvalidOperationException("Sourcing source was not supplied."));
                    executedTools.Add(name);
                    messages.Add(new { role = "tool", tool_call_id = call.GetProperty("id").GetString(),
                        content = JsonSerializer.Serialize(result, _json) });
                    totals.ToolCalls++;
                }
                continue;
            }
            return new CompletionResult(message.GetProperty("content").GetString()
                ?? throw new InvalidDataException($"Azure OpenAI returned no structured {specialist} response."),
                totals.ModelCalls - firstCall, totals.InputTokens - firstInputToken,
                totals.OutputTokens - firstOutputToken, totals.ToolCalls - firstToolCall,
                executedTools.Order(StringComparer.Ordinal).ToArray());
        }
    }

    private static string ReadTextResult(string content)
    {
        SpecialistTextResult result;
        try { result = JsonSerializer.Deserialize<SpecialistTextResult>(content, new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
        }) ?? throw new JsonException(); }
        catch (JsonException ex) { throw new InvalidDataException("Specialist response did not match its required schema.", ex); }
        if (string.IsNullOrWhiteSpace(result.Summary) || result.Summary.Length > 900)
            throw new InvalidDataException("Specialist returned missing or oversized summary text.");
        return result.Summary;
    }

    private static object[] ToolSchemas =>
    [
        new { type = "function", function = new { name = "supplier_catalogue", description = "Return source release and catalogue index.", parameters = new { type = "object", properties = new { }, additionalProperties = false } } },
        new { type = "function", function = new { name = "supplier_list", description = "List supplier records in the source release.", parameters = new { type = "object", properties = new { }, additionalProperties = false } } },
        new { type = "function", function = new { name = "supplier_read", description = "Read a supplier record by id.", parameters = new { type = "object", properties = new { supplierId = new { type = "string" } }, required = new[] { "supplierId" }, additionalProperties = false } } }
    ];

    private static object ExecuteTool(string name, JsonElement args, SourceRelease source) => name switch
    {
        "supplier_catalogue" => new { releaseId = source.ReleaseId, sourceHash = source.Hash,
            supplierCount = source.Suppliers.Count, catalogue = "Synthetic supplier records; not live market availability." },
        "supplier_list" => source.Suppliers.Select(s => new { s.Id, s.Supplier, s.ProductCode, s.Strength,
            s.Formulation, s.Route, s.AvailableUnits, s.LeadDays, s.ObservedAt, s.Quote }).ToArray(),
        "supplier_read" => source.Suppliers.FirstOrDefault(s => s.Id == args.GetProperty("supplierId").GetString()) is { } supplier
            ? new { supplier.Id, supplier.Supplier, supplier.ProductCode, supplier.Strength, supplier.Formulation,
                supplier.Route, supplier.AvailableUnits, supplier.LeadDays, supplier.ObservedAt, supplier.Quote, sourceHash = source.Hash }
            : throw new InvalidOperationException("Unknown supplier id."),
        _ => throw new InvalidOperationException("Unsupported supplier tool.")
    };

    private static object CatalogueFacts(SourceRelease source, ForecastInfo forecast, CriticalityInfo criticality,
        IReadOnlyList<CandidateInfo> candidates, IReadOnlyList<AllocationInfo> allocation) => new
    {
        releaseId = source.ReleaseId, releaseHash = source.Hash, publishedAt = source.PublishedAt,
        source = "Synthetic catalogue", forecast, criticality, candidates, allocation,
        instructions = "Forecast, criticality, candidate eligibility and allocation are deterministic policy results."
    };

    private sealed class RunTotals
    {
        public int InputTokens { get; set; }
        public int OutputTokens { get; set; }
        public int ModelCalls { get; set; }
        public int ToolCalls { get; set; }
    }

    private sealed record SpecialistTextResult(string Summary);
    private sealed record CommunicationResult(string English, string Norwegian, string Summary);
    private sealed record CompletionResult(string Content, int ModelCalls, int InputTokens, int OutputTokens,
        int ToolCalls, IReadOnlyList<string> ToolsUsed);
    private sealed record SpecialistRun(string Summary, CommunicationInfo? Communication, IReadOnlyList<string> ToolsUsed,
        int ModelCalls, int InputTokens, int OutputTokens, int ToolCalls, long DurationMs)
    {
        public SpecialistInfo ToInfo(string name, string model) => new(name, "completed", Summary, "Azure OpenAI",
            model, ToolsUsed, new MetricsInfo(InputTokens, OutputTokens, DurationMs, ModelCalls, ToolCalls));
    }
}
