using SupplyGuard.Core;

namespace SupplyGuard.Api.Infrastructure;

public static class NewsEndpoints
{
    public static void MapSupplyNews(this WebApplication app, Func<HttpContext, bool> validMutation)
    {
        bool Enabled(IConfiguration configuration) => !app.Environment.IsDevelopment() &&
            configuration.GetValue<bool>("News:Enabled");
        app.MapGet("/api/news/configuration", (IConfiguration configuration, SupplyNewsService news) => Results.Ok(new
        {
            available = Enabled(configuration) && news.Configured,
            notice = "Public-news briefings are requested manually and use metered news retrieval plus AI. " +
                "No background polling, raw-article archive or private stock/case data is sent.",
            topics = SupplyNewsService.Topics
        })).RequireAuthorization();
        app.MapPost("/api/news/briefings", async (NewsBriefingRequest request, HttpContext http,
            IConfiguration configuration, SupplyNewsService news, CancellationToken ct) =>
        {
            http.Response.Headers.CacheControl = "no-store, private";
            if (!validMutation(http)) return Results.BadRequest(new { error = "Expected same-origin JSON and X-SupplyGuard-Request: 1." });
            if (!Enabled(configuration) || !news.Configured)
                return Results.Problem("Public news retrieval is not connected. No example stories or fallback feed are substituted.",
                    statusCode: StatusCodes.Status503ServiceUnavailable);
            try
            {
                var briefing = await news.CreateAsync(request, ct);
                app.Logger.LogInformation("Public-news briefing completed for topic {Topic}; items={Items}",
                    request.Topic, briefing.Items.Count);
                return Results.Ok(briefing);
            }
            catch (ArgumentException ex) { app.Logger.LogWarning("Invalid news request: {Reason}", ex.Message); return Results.BadRequest(new { error = ex.Message }); }
            catch (NewsBusyException)
            {
                app.Logger.LogWarning("Concurrent public-news briefing rejected.");
                http.Response.Headers.RetryAfter = "15";
                return Results.Problem("A news briefing is already being prepared. Wait before requesting another.",
                    statusCode: StatusCodes.Status429TooManyRequests);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                app.Logger.LogWarning("Public-news briefing exceeded its request budget.");
                return Results.Problem("News retrieval timed out. No new briefing is confirmed.",
                    statusCode: StatusCodes.Status503ServiceUnavailable);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                app.Logger.LogError(ex, "Public-news retrieval/grounding failed. No source content is logged or cached.");
                return Results.Problem("A current cited news briefing could not be confirmed. Check service access or try again later; no fallback feed was used.",
                    statusCode: StatusCodes.Status503ServiceUnavailable);
            }
        }).RequireAuthorization();
    }
}
