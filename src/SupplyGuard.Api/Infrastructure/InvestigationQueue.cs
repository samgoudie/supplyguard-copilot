using System.Threading.Channels;
using SupplyGuard.Core;

namespace SupplyGuard.Api.Infrastructure;

public sealed class InvestigationQueue
{
    private readonly Channel<string> _channel = Channel.CreateBounded<string>(new BoundedChannelOptions(32)
    {
        FullMode = BoundedChannelFullMode.Wait,
        SingleReader = true,
        SingleWriter = false
    });
    public ValueTask EnqueueAsync(string id, CancellationToken ct) => _channel.Writer.WriteAsync(id, ct);
    public IAsyncEnumerable<string> ReadAllAsync(CancellationToken ct) => _channel.Reader.ReadAllAsync(ct);
}

public sealed class InvestigationWorker(
    InvestigationQueue queue, ICaseStore store, IAgentService agent, ISourceReleaseStore sourceStore,
    CaseInvestigator investigator, ILogger<InvestigationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var id in queue.ReadAllAsync(stoppingToken))
        {
            try { await InvestigateAsync(id, stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex)
            {
                logger.LogError(ex, "Investigation failed for case {CaseId}", id);
                await RecordFailureAsync(id, ex.Message, stoppingToken);
            }
        }
    }

    private async Task InvestigateAsync(string id, CancellationToken ct)
    {
        var item = await store.GetAsync(id, ct);
        if (item is null) return;
        if (item.Status != "investigating") return;
        var sourceId = item.Evidence.Count == 0 || !item.Evidence[0].Id.StartsWith("release-", StringComparison.Ordinal)
            ? null : item.Evidence[0].Id["release-".Length..];
        var source = sourceId is null ? null : await sourceStore.LoadAsync(item.Scenario, sourceId, ct);
        if (source is null) throw new InvalidDataException("Persisted source release is missing; investigation stopped.");
        var (output, metrics) = await agent.RunAsync(source, ct);
        await investigator.CompleteAsync(id, item.Version, source, output, metrics, ct);
    }

    private async Task RecordFailureAsync(string id, string message, CancellationToken ct)
    {
        var item = await store.GetAsync(id, ct);
        if (item is null || item.Status != "investigating") return;
        var next = item with
        {
            Status = "failed", Version = item.Version + 1, UpdatedAt = DateTimeOffset.UtcNow,
            Error = message.Length > 500 ? message[..500] : message,
            Specialists = item.Specialists.Select(s => new SpecialistInfo(s.Name, "notReported",
                "Per-specialist activity was not retained for this failed investigation.", "Not recorded")).ToArray(),
            Activity = item.Activity.Append(new ActivityInfo(DateTimeOffset.UtcNow, "Workflow", "error", "Investigation stopped; no recommendation or action was generated.")).ToArray()
        };
        await store.ReplaceAsync(next, item.Version, ct);
    }
}
