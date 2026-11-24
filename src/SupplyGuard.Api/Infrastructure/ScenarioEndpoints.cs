using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using SupplyGuard.Core;

namespace SupplyGuard.Api.Infrastructure;

public static class ScenarioEndpoints
{
    public static void MapScenarioPlanning(this WebApplication app, Func<HttpContext, bool> validMutation,
        Func<ClaimsPrincipal, IConfiguration, string?> getFunctionBackend)
    {
        app.MapGet("/api/scenario-runs/configuration", (ScenarioRunner runner) => Results.Ok(runner.Configuration)).RequireAuthorization();
        app.MapPost("/api/scenario-runs/preflight", (HttpContext http, ScenarioRunner runner, CancellationToken ct) =>
            Handle(async () => !validMutation(http)
                ? Results.BadRequest(new { error = "Expected same-origin JSON and X-SupplyGuard-Request: 1." })
                : Results.Ok(await runner.PreflightAsync(ct)))).RequireAuthorization();
        app.MapGet("/api/scenario-runs", (HttpContext http, ScenarioRunner runner, CancellationToken ct) =>
            Handle(async () => Results.Ok(await runner.ListAsync(Owner(http), ct)))).RequireAuthorization();
        app.MapPost("/api/scenario-runs", (ScenarioParameters request, HttpContext http, ScenarioRunner runner, CancellationToken ct) =>
            Handle(async () =>
            {
                if (!validMutation(http)) return Results.BadRequest(new { error = "Expected same-origin JSON and X-SupplyGuard-Request: 1." });
                ScenarioRunner.ValidateId(request.RunId ?? "");
                var run = await runner.CreateAsync(request, Owner(http), ct);
                return Results.Accepted($"/api/scenario-runs/{run.Id}", run);
            })).RequireAuthorization();
        app.MapGet("/api/scenario-runs/{id}", (string id, HttpContext http, ScenarioRunner runner, CancellationToken ct) =>
            Handle(async () =>
            {
                var run = await runner.ReadAsync(id, ct);
                return run is null || run.Owner != Owner(http) ? Results.NotFound() : Results.Ok(run);
            })).RequireAuthorization();
        app.MapGet("/api/scenario-runs/{id}/result", (string id, HttpContext http, ScenarioRunner runner, CancellationToken ct) =>
            Handle(async () =>
            {
                var run = await runner.ReadAsync(id, ct);
                return run is null || run.Owner != Owner(http) ? Results.NotFound() : Results.Ok(await runner.ResultAsync(run, ct));
            })).RequireAuthorization();
        app.MapPost("/api/scenario-runs/{id}/cancel", (string id, HttpContext http, ScenarioRunner runner, CancellationToken ct) =>
            Handle(async () =>
            {
                if (!validMutation(http)) return Results.BadRequest(new { error = "Expected same-origin JSON and X-SupplyGuard-Request: 1." });
                var run = await runner.ReadAsync(id, ct);
                if (run is null || run.Owner != Owner(http)) return Results.NotFound();
                await runner.CancelRunAsync(run, ct);
                return Results.Accepted($"/api/scenario-runs/{id}", new { status = "cancellationRequested" });
            })).RequireAuthorization();
        app.MapPost("/internal/scenario-runs/{id}/advance", (string id, HttpContext http, ScenarioRunner runner,
            IConfiguration config, CancellationToken ct) =>
            Handle(async () => getFunctionBackend(http.User, config) is not { } backend ? Results.Forbid() :
                Results.Ok(new { status = await runner.AdvanceAsync(id, backend, ct) })))
            .RequireAuthorization(new AuthorizeAttribute { AuthenticationSchemes = "FunctionBearer" });

        async Task<IResult> Handle(Func<Task<IResult>> action)
        {
            try { return await action(); }
            catch (ArgumentException ex) { app.Logger.LogWarning("Invalid scenario request: {Reason}", ex.Message); return Results.BadRequest(new { error = ex.Message }); }
            catch (ScenarioConflictException ex) { return Results.Conflict(new { error = ex.Message }); }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                app.Logger.LogError(ex, "Scenario planning request failed.");
                return Results.Problem(ex is InvalidOperationException ? ex.Message :
                    "The Fabric scenario request could not be confirmed. Retry using the same submission ID; do not assume completion.",
                    statusCode: StatusCodes.Status503ServiceUnavailable);
            }
        }
    }

    private static string Owner(HttpContext http) => http.User.Claims.FirstOrDefault(c =>
        c.Type is "oid" or "http://schemas.microsoft.com/identity/claims/objectidentifier")?.Value
        ?? throw new InvalidOperationException("The scenario request has no authenticated object identity.");
}
