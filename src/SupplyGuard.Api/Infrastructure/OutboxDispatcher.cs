using System.Net.Http.Headers;
using System.Net.Http.Json;
using Azure.Core;
using Azure.Identity;

namespace SupplyGuard.Api.Infrastructure;

public sealed class OutboxDispatcher(
    IServiceProvider services, IConfiguration configuration, IHttpClientFactory clients, ILogger<OutboxDispatcher> logger) : BackgroundService
{
    private readonly DefaultAzureCredential _credential = new();
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = services.CreateScope();
                var store = scope.ServiceProvider.GetRequiredService<ICaseStore>();
                var messages = await store.PendingOutboxAsync(stoppingToken);
                foreach (var message in messages)
                {
                    try
                    {
                        await DeliverAsync(message, stoppingToken);
                        await store.MarkOutboxDeliveredAsync(message.Id, null, stoppingToken);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        logger.LogWarning(ex, "Workflow outbox delivery failed for {CaseId}", message.CaseId);
                        await store.MarkOutboxDeliveredAsync(message.Id, ex.Message, stoppingToken);
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogError(ex, "Workflow outbox polling failed"); }
            await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);
        }
    }
    private async Task DeliverAsync(WorkflowOutboxMessage message, CancellationToken ct)
    {
        EnsureBackendRoute(message, WorkflowBackendRouting.AllowsUnmappedLegacy(configuration));
        var backend = message.Backend ?? WorkflowBackendRouting.Legacy;
        var (baseUrl, audience) = WorkflowBackendRouting.GetEndpoint(configuration, backend);
        var token = await _credential.GetTokenAsync(new TokenRequestContext([$"{audience.TrimEnd('/')}/.default"]), ct);
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/{(message.Event == "start" ? "start" : "signal")}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
        request.Content = JsonContent.Create(new
        {
            caseId = message.CaseId, instanceId = message.InstanceId, version = message.Version,
            apiBaseUrl = configuration["Workflow:ApiBaseUrl"], @event = message.Event
        });
        using var response = await clients.CreateClient().SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"Durable Function returned {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync(ct)}");
    }

    internal static void EnsureBackendRoute(WorkflowOutboxMessage message, bool allowUnmappedLegacy = true)
    {
        if (message.OwnerCaseId is null && message.Backend is null && message.OwnerStartVersion is null)
        {
            if (allowUnmappedLegacy) return;
            throw new InvalidOperationException("The legacy workflow message has no recorded owner; reconcile it before enabling dual-backend routing.");
        }
        if (!string.Equals(message.OwnerCaseId, message.CaseId, StringComparison.Ordinal) ||
            message.Backend is not ("legacy" or "scheduler") ||
            message.OwnerStartVersion is not int startVersion ||
            message.InstanceId != $"{message.CaseId}-{startVersion}" ||
            (message.Event == "start" && message.Version != startVersion))
            throw new InvalidOperationException("The workflow instance is not owned by this case and recorded backend.");
    }
}
