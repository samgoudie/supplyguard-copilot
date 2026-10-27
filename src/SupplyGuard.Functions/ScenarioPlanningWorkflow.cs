using System.Net.Http.Headers;
using System.Net.Http.Json;
using Azure.Core;
using Azure.Identity;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace SupplyGuard.Functions;

public sealed class ScenarioPlanningWorkflow(IConfiguration configuration, IHttpClientFactory clients,
    ILogger<ScenarioPlanningWorkflow> logger)
{
    [Function("ScenarioPlanningOrchestrator")]
    public static async Task<string> Run([OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var id = context.GetInput<string>() ?? throw new InvalidOperationException("Scenario ID missing.");
        var deadline = context.CurrentUtcDateTime.AddHours(24);
        while (context.CurrentUtcDateTime < deadline)
        {
            var status = await context.CallActivityAsync<string>("AdvanceScenarioPlanning", id,
                TaskOptions.FromRetryPolicy(new RetryPolicy(5, TimeSpan.FromSeconds(15))));
            if (status is "completed" or "failed" or "cancelled" or "cleanupRequired") return status;
            await context.CreateTimer(context.CurrentUtcDateTime.AddSeconds(20), CancellationToken.None);
        }
        throw new TimeoutException("Scenario cleanup has not completed within 24 hours. An operator must check owned capacity.");
    }

    [Function("AdvanceScenarioPlanning")]
    public async Task<string> Advance([ActivityTrigger] string id, CancellationToken ct)
    {
        if (!Guid.TryParseExact(id, "N", out _)) throw new InvalidDataException("Invalid scenario ID.");
        var baseUrl = configuration["Workflow:ApiBaseUrl"]
            ?? throw new InvalidOperationException("Workflow:ApiBaseUrl is required.");
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var url) || url.Scheme != "https")
            throw new InvalidOperationException("Scenario callbacks require the configured HTTPS API endpoint.");
        var audience = configuration["Workflow:ApiAudience"]
            ?? throw new InvalidOperationException("Workflow:ApiAudience is required.");
        var token = await new DefaultAzureCredential().GetTokenAsync(
            new TokenRequestContext([$"{audience.TrimEnd('/')}/.default"]), ct);
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl.TrimEnd('/')}/internal/scenario-runs/{id}/advance");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
        request.Content = JsonContent.Create(new { });
        using var response = await clients.CreateClient().SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            logger.LogError("Scenario activity callback returned {Status} for {RunId}.", (int)response.StatusCode, id);
            throw new HttpRequestException("Scenario callback was not confirmed.");
        }
        var body = await response.Content.ReadFromJsonAsync<AdvanceResponse>(cancellationToken: ct)
            ?? throw new InvalidDataException("Scenario callback returned no status.");
        if (body.Status == "cleanupRequired")
            logger.LogCritical("Scenario {RunId} requires operator reconciliation; capacity may still be billable.", id);
        return body.Status;
    }

    private sealed record AdvanceResponse(string Status);
}
