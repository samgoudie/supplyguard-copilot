using System.Security.Claims;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Identity.Web;
using Microsoft.Identity.Client;
using Microsoft.AspNetCore.HttpOverrides;
using SupplyGuard.Api.Infrastructure;
using SupplyGuard.Core;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls(builder.Configuration["ASPNETCORE_URLS"] ?? "http://localhost:5080");
builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter(System.Text.Json.JsonNamingPolicy.CamelCase));
});

var profile = builder.Configuration["Workflow:Profile"];
if (!builder.Environment.IsDevelopment())
{
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedProto;
        options.KnownNetworks.Clear();
        options.KnownProxies.Clear();
    });
}
if (builder.Environment.IsDevelopment() && profile == "Replay")
{
    builder.Services.AddSingleton<ICaseStore, ReplayFileCaseStore>();
    builder.Services.AddSingleton<IEvidenceStore, ReplayEvidenceStore>();
    builder.Services.AddSingleton<ISourceReleaseStore, ReplaySourceReleaseStore>();
    builder.Services.AddSingleton<IAgentService, ReplayAgentService>();
}
else
{
    if (builder.Environment.IsDevelopment() || !string.Equals(profile, "Live", StringComparison.Ordinal))
        throw new InvalidOperationException("Only Development+Replay and non-Development+Live profiles are supported. Azure cannot use Replay.");
    foreach (var name in new[] { "ConnectionStrings:SupplyGuard", "Authentication:Instance", "Authentication:TenantId",
                 "Authentication:ClientId", "Authentication:ClientSecret", "Authentication:Audience",
                 "Authentication:AllowedUserObjectId", "AzureOpenAI:Endpoint", "AzureOpenAI:Deployment", "AzureOpenAI:ModelVersion",
                 "Lake:ServiceUri", "Lake:FileSystem", "Blob:ServiceUri", "Workflow:FunctionUrl", "Workflow:FunctionAudience", "Workflow:ApiBaseUrl",
                 "Workflow:ApiAudience", "Workflow:ApiIdentityObjectId", "Workflow:FunctionIdentityObjectId" })
        if (string.IsNullOrWhiteSpace(builder.Configuration[name]))
            throw new InvalidOperationException($"Missing required Azure setting: {name}.");
    foreach (var name in new[] { "AzureOpenAI:Endpoint", "Lake:ServiceUri", "Blob:ServiceUri", "Workflow:FunctionUrl", "Workflow:ApiBaseUrl" })
        if (!Uri.TryCreate(builder.Configuration[name], UriKind.Absolute, out var address) || address.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException($"{name} must be an absolute HTTPS URI.");
    if (!Uri.TryCreate(builder.Configuration["Lake:ServiceUri"], UriKind.Absolute, out var lakeUri) ||
        !lakeUri.Host.EndsWith(".dfs.core.windows.net", StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("Lake:ServiceUri must be an Azure Data Lake Storage Gen2 DFS endpoint.");
    if (!Guid.TryParse(builder.Configuration["Authentication:TenantId"], out _) ||
        !Guid.TryParse(builder.Configuration["Authentication:AllowedUserObjectId"], out _))
        throw new InvalidOperationException("Authentication:TenantId and Authentication:AllowedUserObjectId must be Entra object IDs.");
    builder.Services.AddSingleton<ICaseStore, SqlCaseStore>();
    builder.Services.AddSingleton<IEvidenceStore, AzureBlobEvidenceStore>();
    builder.Services.AddSingleton<ISourceReleaseStore, AzureDataLakeSourceReleaseStore>();
}

if (builder.Environment.IsDevelopment() && profile == "Replay")
{
    builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = "DevelopmentReplay";
        options.DefaultChallengeScheme = "DevelopmentReplay";
    }).AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, ReplayAuthHandler>("DevelopmentReplay", _ => { });
}
else
{
    var authentication = builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.DefaultSignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
    });
    authentication.AddMicrosoftIdentityWebApp(builder.Configuration.GetSection("Authentication"))
        .EnableTokenAcquisitionToCallDownstreamApi()
        .AddInMemoryTokenCaches();
    builder.Services.Configure<OpenIdConnectOptions>(OpenIdConnectDefaults.AuthenticationScheme, options =>
    {
        options.ResponseType = "code";
        options.UsePkce = true;
    });
    builder.Services.AddAuthentication().AddJwtBearer("FunctionBearer", options =>
        {
            var tenant = builder.Configuration["Authentication:TenantId"];
            options.Authority = builder.Configuration["Authentication:Authority"] ?? $"https://login.microsoftonline.com/{tenant}/v2.0";
            options.Audience = builder.Configuration["Authentication:Audience"];
            options.TokenValidationParameters.ValidIssuers =
            [
                $"https://login.microsoftonline.com/{tenant}/v2.0",
                $"https://sts.windows.net/{tenant}/"
            ];
            options.RequireHttpsMetadata = true;
        });
    builder.Services.Configure<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme, options =>
    {
        options.Cookie.Name = "__Host-SupplyGuard";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.SlidingExpiration = true;
    });
}
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
});
builder.Services.AddSingleton<InvestigationQueue>();
builder.Services.AddSingleton<CaseInvestigator>();
if (builder.Environment.IsDevelopment() && profile == "Replay")
    builder.Services.AddHostedService<InvestigationWorker>();
if (!(builder.Environment.IsDevelopment() && profile == "Replay"))
    builder.Services.AddHostedService<OutboxDispatcher>();
builder.Services.AddHttpClient();
builder.Services.AddHttpClient("PublicNews")
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddHttpClient("fabric-chat", client =>
{
    client.Timeout = TimeSpan.FromSeconds(155);
    client.MaxResponseContentBufferSize = 1_048_576;
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddScoped<FabricChat>();
builder.Services.AddHttpClient<MedicineResearch>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(20);
    client.MaxResponseContentBufferSize = 1_048_576;
    client.DefaultRequestHeaders.UserAgent.ParseAdd("SupplyGuard/1.0");
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddSingleton(services => new SupplyNewsService(
    builder.Configuration["News:AppId"], builder.Configuration["AzureOpenAI:Endpoint"],
    builder.Configuration["AzureOpenAI:Deployment"], services.GetRequiredService<IHttpClientFactory>().CreateClient("PublicNews"),
    new Azure.Identity.DefaultAzureCredential(), builder.Configuration["AzureOpenAI:ApiVersion"] ?? "2024-10-21"));
builder.Services.AddSingleton<ScenarioRunner>();
builder.Services.AddHostedService<ScenarioDispatcher>();
switch (builder.Configuration["DataSource:Provider"])
{
    case null or "" or "Application":
        builder.Services.AddSingleton<IOperationalDataSource, ApplicationScenarioDataSource>();
        break;
    case "Fabric":
        builder.Services.AddSingleton<IOperationalDataSource, FabricOperationalDataSource>();
        break;
    case "LocalFixture" when builder.Environment.IsDevelopment() && profile == "Replay":
        builder.Services.AddSingleton<IOperationalDataSource, ReplayFabricDataSource>();
        break;
    default:
        throw new InvalidOperationException("DataSource:Provider must be Application or Fabric; no fallback is permitted.");
}

var app = builder.Build();
if (!builder.Environment.IsDevelopment())
    app.UseForwardedHeaders();
await app.Services.GetRequiredService<ICaseStore>().InitializeAsync(CancellationToken.None);
await app.Services.GetRequiredService<IEvidenceStore>().InitializeAsync(CancellationToken.None);
await app.Services.GetRequiredService<ISourceReleaseStore>().InitializeAsync(CancellationToken.None);
if (!builder.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("Diagnostics:RunDeploymentProbe"))
{
    using var probeTimeout = new CancellationTokenSource(TimeSpan.FromMinutes(4));
    var source = SyntheticSourceGenerator.Create("normal-shortage", DateTimeOffset.UtcNow);
    foreach (var model in new[] { ("gpt-5.4-mini", "2026-03-17"), ("gpt-5-mini", "2025-08-07") })
    {
        var probeConfiguration = new ConfigurationBuilder().AddConfiguration(builder.Configuration)
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AzureOpenAI:Deployment"] = model.Item1,
                ["AzureOpenAI:ModelVersion"] = model.Item2
            }).Build();
        var probe = new AzureOpenAiAgentService(probeConfiguration, app.Services.GetRequiredService<IHttpClientFactory>().CreateClient());
        var (_, metrics) = await probe.RunAsync(source, probeTimeout.Token);
        app.Logger.LogInformation("DEPLOYMENT_PROBE passed model={Model} input={Input} output={Output} calls={Calls} tools={Tools} durationMs={Duration}",
            model.Item1, metrics.InputTokens, metrics.OutputTokens, metrics.ModelCalls, metrics.ToolCalls, metrics.DurationMs);
    }
}
app.UseDefaultFiles();
app.UseStaticFiles();
app.Use(async (context, next) =>
{
    if ((context.Request.Path == "/api/chat" || context.Request.Path.StartsWithSegments("/api/scenario-runs") ||
        context.Request.Path.StartsWithSegments("/api/news")) &&
        HttpMethods.IsPost(context.Request.Method))
    {
        var bodyLimit = context.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpMaxRequestBodySizeFeature>();
        if (bodyLimit is { IsReadOnly: false }) bodyLimit.MaxRequestBodySize = 32 * 1024;
    }
    await next();
});
app.UseAuthentication();
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/api") || context.Request.Path.StartsWithSegments("/readyz"))
    {
        if (builder.Environment.IsDevelopment() && profile == "Replay")
        {
            context.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim("oid", "cdc201d6-d8e1-4293-8048-3ffd1462131c"),
                new Claim("tid", "b1687307-eff6-4c06-98a5-b11dd5b1c503"),
                new Claim(ClaimTypes.Name, "SupplyGuard Local User"),
                new Claim(ClaimTypes.Email, "local@supplyguard.local")
            }, "DevelopmentReplay"));
        }
        else if (context.User.Identity?.IsAuthenticated != true)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { error = "Sign in to access SupplyGuard." });
            return;
        }
        else if (!IsAllowed(context.User, builder.Configuration))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new { error = "This account is not authorised for SupplyGuard." });
            return;
        }
    }
    await next();
});
app.UseAuthorization();

app.MapGet("/healthz", () => Results.Ok(new { status = "ok" })).AllowAnonymous();
app.MapGet("/readyz", async (ICaseStore store, IEvidenceStore evidence, ISourceReleaseStore sources,
    IOperationalDataSource operationalData, IConfiguration config, CancellationToken ct) =>
{
    try
    {
        var database = await store.IsReadyAsync(ct);
        var blob = await evidence.IsReadyAsync(ct);
        var lake = await sources.IsReadyAsync(ct);
        var snapshot = await operationalData.LoadAsync(ct);
        var model = builder.Environment.IsDevelopment() && profile == "Replay" ||
            !string.IsNullOrWhiteSpace(config["AzureOpenAI:Endpoint"]) &&
            !string.IsNullOrWhiteSpace(config["AzureOpenAI:Deployment"]);
        var ready = database && blob && lake && model;
        return Results.Json(new
        {
            status = ready ? "ready" : "notReady",
            checks = new
            {
                databaseSchemaAndConnectivity = database ? "ready" : "notReady",
                blobEvidenceContainerAndRead = blob ? "ready" : "notReady",
                adlsFileSystem = lake ? "ready" : "notReady",
                operationalDataset = snapshot.Source.Health,
                modelConfiguration = model ? "configured" : "notReady",
                durableWorkflow = builder.Environment.IsDevelopment() && profile == "Replay" ? "notUsedLocally" : "notProbed"
            },
            limitations = new[]
            {
                "Model readiness checks configuration only; it does not call Azure OpenAI or verify deployment access.",
                "Durable Functions readiness is not probed by this API endpoint."
            }
        }, statusCode: ready ? StatusCodes.Status200OK : StatusCodes.Status503ServiceUnavailable);
    }
    catch (Exception ex) when (ex is not OperationCanceledException)
    {
        app.Logger.LogError(ex, "Backing-service readiness probe failed.");
        return Results.Json(new
        {
            status = "notReady",
            checks = new { backingServices = "probeFailed" },
            limitations = new[]
            {
                "Readiness checks verify SQL schema/connectivity, Blob container/list access and ADLS filesystem access only.",
                "Model readiness checks configuration only; it does not verify inference access.",
                "Durable Functions readiness is not probed."
            }
        }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
}).RequireAuthorization();

app.Use(async (http, next) =>
{
    if (HttpMethods.IsPost(http.Request.Method) && http.Request.Path.StartsWithSegments("/api/cases") &&
        http.User.Identity?.IsAuthenticated == true && ValidMutation(http))
    {
        try { await http.RequestServices.GetRequiredService<IOperationalDataSource>().LoadAsync(http.RequestAborted); }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            app.Logger.LogWarning(ex, "Case mutation blocked because current verified observations are unavailable.");
            await Results.Problem("Case changes require current verified observations. Historical snapshots are read-only.",
                statusCode: StatusCodes.Status503ServiceUnavailable).ExecuteAsync(http);
            return;
        }
    }
    await next();
});

async Task<IResult> ReadWorkspace(HttpContext http, ICaseStore store, IConfiguration config,
    IOperationalDataSource operationalData, CancellationToken ct, bool historical)
{
    http.Response.Headers.CacheControl = "no-store, private";
    OperationalSnapshot snapshot;
    try { snapshot = historical ? await operationalData.LoadHistoricalAsync(ct) : await operationalData.LoadAsync(ct); }
    catch (Exception ex) when (ex is not OperationCanceledException)
    {
        app.Logger.LogError(ex, "Configured operational dataset could not be loaded or verified.");
        return Results.Problem("The configured operational dataset is unavailable, stale or invalid. No generated fallback was used.",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
    var cases = await store.ListAsync(ct);
    var isReplay = builder.Environment.IsDevelopment() && profile == "Replay";
    var geography = isReplay ? "Local machine (no inference)" : config["Runtime:Geography"] ?? "Sweden Central";
    var data = new WorkspaceResponse(
        new UserInfo(http.User.Identity?.Name ?? "SupplyGuard user", http.User.FindFirstValue(ClaimTypes.Email) ?? ""),
        new RuntimeInfo(isReplay ? "Local Development + Replay" : "Azure Live",
            isReplay ? "Deterministic Replay" : "Azure OpenAI",
            config["AzureOpenAI:Deployment"] ?? "Replay v1",
            isReplay ? "replay-v1" : config["AzureOpenAI:ModelVersion"] ?? "configured deployment",
            geography, isReplay ? "Local in-process replay worker; no Durable Functions" : "Isolated .NET 8 Durable Functions; approval-gated"),
        cases, snapshot.Medicines, snapshot.Scenarios,
        new[]
        {
            new ReadinessItem("Authentication", isReplay ? "ready" : "configured", isReplay ? "Development-only replay principal." : "Microsoft Entra ID sign-in with tenant and object ID allowlist."),
            new ReadinessItem("Persistence", isReplay ? "ready" : "configured", isReplay ? "Persistent local JSON file; no in-memory fallback." : "Azure SQL with managed identity and optimistic version checks."),
            new ReadinessItem("Source releases", isReplay ? "ready" : "configured", isReplay ? "Local persisted synthetic release stages." : "ADLS Gen2 raw, validated and curated records with manifest and final publish marker."),
            new ReadinessItem("Evidence exports", isReplay ? "ready" : "configured", isReplay ? "Local synthetic source evidence." : "Azure Blob Storage via managed identity."),
            new ReadinessItem("Model", isReplay ? "replay" : "configured", isReplay ? "Deterministic outputs are labelled Replay." : "Azure OpenAI live calls; no silent fallback."),
            new ReadinessItem("Operational dataset", snapshot.Source.Health, snapshot.Source.Label + ". " + snapshot.Source.Detail)
        }, snapshot.Source, snapshot.ReadOnly);
    return Results.Ok(data);
}

app.MapGet("/api/workspace", (HttpContext http, ICaseStore store, IConfiguration config,
    IOperationalDataSource operationalData, CancellationToken ct) =>
    ReadWorkspace(http, store, config, operationalData, ct, false)).RequireAuthorization();
app.MapGet("/api/workspace/history", (HttpContext http, ICaseStore store, IConfiguration config,
    IOperationalDataSource operationalData, CancellationToken ct) =>
    ReadWorkspace(http, store, config, operationalData, ct, true)).RequireAuthorization();

app.MapScenarioPlanning(ValidMutation, WorkflowBackendRouting.GetFunctionBackend);
app.MapSupplyNews(ValidMutation);

static bool ChatServiceUnavailable(Exception ex) => ex is HttpRequestException or
    ModelContextProtocol.McpException or InvalidDataException or TimeoutException or Azure.RequestFailedException;

app.MapGet("/api/chat", async (HttpContext http, FabricChat fabric) =>
{
    var replay = builder.Environment.IsDevelopment() && profile == "Replay";
    var available = replay;
    var loginRequired = false;
    var notice = replay ? SupplyChat.ReplayNotice
        : "Fabric data agent is not connected. No live chat answers are available. No Replay fallback is used.";
    if (!replay && fabric.Configured)
    {
        try
        {
            var tokens = http.RequestServices.GetRequiredService<ITokenAcquisition>();
            var token = await tokens.GetAccessTokenForUserAsync(FabricChat.Scopes,
                authenticationScheme: OpenIdConnectDefaults.AuthenticationScheme, user: http.User);
            await fabric.VerifyAsync(token, http.RequestAborted);
            available = true;
            notice = "Read-only Fabric data agent using your delegated identity. Generated data, not real medicine availability. No actions or Replay fallback.";
        }
        catch (Exception ex) when (ex is MicrosoftIdentityWebChallengeUserException or MsalUiRequiredException)
        {
            loginRequired = true;
            notice = "Sign in again to authorise delegated Fabric access. No shared elevated identity or Replay fallback is used.";
        }
        catch (Exception ex) when (ChatServiceUnavailable(ex) ||
            ex is OperationCanceledException && !http.RequestAborted.IsCancellationRequested)
        {
            app.Logger.LogWarning("Fabric chat availability failed: {FailureType}", ex.GetType().Name);
            notice = "The published Fabric data agent is unavailable. Check capacity, permissions and publishing. No Replay fallback is used.";
        }
    }
    return Results.Ok(new
    {
        available,
        mode = replay ? "replay" : available ? "fabric" : "notConnected",
        notice,
        loginRequired,
        maxMessages = SupplyChat.MaxMessages,
        maxMessageLength = SupplyChat.MaxMessageLength,
        prompts = SupplyChat.Prompts
    });
}).RequireAuthorization();

app.MapPost("/api/chat", async (ChatRequest request, HttpContext http, IOperationalDataSource operationalData,
    FabricChat fabric, CancellationToken ct) =>
{
    if (!ValidMutation(http))
        return Results.BadRequest(new { error = "Expected same-origin JSON and X-SupplyGuard-Request: 1." });
    if (builder.Environment.IsDevelopment() && profile == "Replay")
    {
        try
        {
            var local = await operationalData.LoadAsync(ct);
            if (SupplyChat.Validate(request, local.Medicines.Select(m => m.Id).ToArray()) is { } error)
                return Results.BadRequest(new { error });
            return Results.Ok(SupplyChat.Reply(request, local.Medicines));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            app.Logger.LogWarning(ex, "Local chat requires current verified observations; no catalogue fallback was used.");
            return Results.Problem("Local chat could not verify the current dataset. No fallback answer was used.",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }
    if (!fabric.Configured)
        return Results.Problem("Fabric data agent is not connected. No answer was generated and no Replay fallback was used.",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    try
    {
        var snapshot = await operationalData.LoadAsync(ct);
        if (snapshot.Dataset is null) throw new InvalidOperationException("A verified Fabric dataset is required.");
        if (SupplyChat.Validate(request, snapshot.Medicines.Select(m => m.Id).ToArray()) is { } error)
            return Results.BadRequest(new { error });
        var tokens = http.RequestServices.GetRequiredService<ITokenAcquisition>();
        var token = await tokens.GetAccessTokenForUserAsync(FabricChat.Scopes,
            authenticationScheme: OpenIdConnectDefaults.AuthenticationScheme, user: http.User);
        return Results.Ok(await fabric.ReplyAsync(request, snapshot, token, ct));
    }
    catch (Exception ex) when (ex is MicrosoftIdentityWebChallengeUserException or MsalUiRequiredException)
    {
        app.Logger.LogWarning("Fabric chat requires refreshed delegated consent.");
        return Results.Problem("Sign in again to authorise delegated Fabric access. No answer or Replay fallback was generated.",
            statusCode: StatusCodes.Status401Unauthorized);
    }
    catch (OperationCanceledException) when (!ct.IsCancellationRequested)
    {
        app.Logger.LogWarning("Fabric data-agent request exceeded its time budget.");
        return Results.Problem("The Fabric data-agent request timed out. No answer was received.",
            statusCode: StatusCodes.Status504GatewayTimeout);
    }
    catch (Exception ex) when (ChatServiceUnavailable(ex))
    {
        app.Logger.LogWarning("Fabric chat query failed: {FailureType}", ex.GetType().Name);
        return Results.Problem("The Fabric data-agent query failed or its source is unavailable. No answer or Replay fallback was generated.",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
}).RequireAuthorization();

app.MapGet("/api/research", async (string medicineId, MedicineResearch research,
    IOperationalDataSource operationalData, CancellationToken ct) =>
{
    try
    {
        var snapshot = await operationalData.LoadAsync(ct);
        var medicine = snapshot.Medicines.FirstOrDefault(item => item.Id == medicineId);
        if (medicine is null) return Results.BadRequest(new { error = "Choose a medicine from the current catalogue." });
        return Results.Ok(await research.SearchAsync(medicine.Product.Name, ct));
    }
    catch (OperationCanceledException) when (!ct.IsCancellationRequested)
    {
        app.Logger.LogWarning("Regulator research exceeded its request budget.");
        return Results.Problem("The regulator search timed out. No search results were received.",
            statusCode: StatusCodes.Status504GatewayTimeout);
    }
    catch (Exception ex) when (ex is HttpRequestException or System.Text.Json.JsonException or
        InvalidDataException or Azure.RequestFailedException)
    {
        app.Logger.LogWarning("Regulator research failed: {FailureType}", ex.GetType().Name);
        return Results.Problem("Official regulator research or its catalogue source is unavailable. No results were substituted.",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
}).RequireAuthorization();

app.MapPost("/api/cases", async (CreateCaseRequest request, HttpContext http, ICaseStore store,
    IEvidenceStore evidence, ISourceReleaseStore sources, IOperationalDataSource operationalData, CancellationToken ct) =>
{
    if (!ValidMutation(http)) return Results.BadRequest(new { error = "Expected same-origin JSON and X-SupplyGuard-Request: 1." });
    var now = DateTimeOffset.UtcNow;
    OperationalSnapshot snapshot;
    SourceRelease source;
    try
    {
        snapshot = await operationalData.LoadAsync(ct);
        if (!snapshot.MatchesRelease(request.DatasetReleaseId))
            return Results.Conflict(new { error = "The dataset changed or was not specified. Refresh the workspace before creating a case." });
        if (!snapshot.Scenarios.Any(x => x.Id == request.Scenario))
            return Results.BadRequest(new { error = "Choose a scenario supported by the configured data source." });
        var medicineId = request.MedicineId ?? snapshot.Medicines[0].Id;
        if (!snapshot.Medicines.Any(x => x.Id == medicineId))
            return Results.BadRequest(new { error = "Choose a medicine in the current dataset." });
        if ((await store.ListAsync(ct)).Any(c => SupplyRules.IsCurrentCase(c) &&
            string.Equals(c.Product.Code, medicineId, StringComparison.OrdinalIgnoreCase)))
            return Results.Conflict(new { error = "A current case already exists for this medicine." });
        source = snapshot.CreateSource(request.Scenario, medicineId, now);
        await sources.PublishAsync(source, ct);
        await evidence.StoreReleaseAsync(source, ct);
    }
    catch (Exception ex) when (ex is not OperationCanceledException)
    {
        app.Logger.LogError(ex, "Operational source publication failed for scenario {Scenario}.", request.Scenario);
        return Results.Problem("Operational source publication failed; no case was created and no fallback was used.",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
    var selectedScenario = snapshot.Scenarios.Single(s => s.Id == request.Scenario);
    var item = new SupplyCase(
        Guid.NewGuid().ToString("N"), $"{selectedScenario.Name}: {source.Product.Name}",
        source.Product, source.Scenario, "open", 1, now, now, source.Stock,
        new[]
        {
            new SpecialistInfo("Prediction", "queued", "Waiting for investigation."),
            new SpecialistInfo("Criticality", "queued", "Waiting for investigation."),
            new SpecialistInfo("Sourcing", "queued", "Waiting for investigation."),
            new SpecialistInfo("Allocation", "queued", "Waiting for investigation."),
            new SpecialistInfo("Communication", "queued", "Waiting for investigation.")
        }, null, null, [], [], null, null, new ApprovalInfo("notRequested", null, null, null), null,
        source.Evidence, [new ActivityInfo(now, snapshot.Source.Label, "created", "Generated source release persisted with immutable provenance; no patient data.")],
        new MetricsInfo(0, 0, 0, 0, 0), null);
    if (!await store.InsertAsync(item, ct)) return Results.Conflict(new { error = "A current case already exists for this medicine." });
    return Results.Ok(item);
}).RequireAuthorization();

app.MapPost("/api/cases/{id}/supersede", async (string id, SupersedeCaseRequest request, HttpContext http,
    ICaseStore store, CancellationToken ct) =>
{
    if (!ValidMutation(http)) return Results.BadRequest(new { error = "Expected same-origin JSON and X-SupplyGuard-Request: 1." });
    if (string.IsNullOrWhiteSpace(request.RetainedCaseId) || id == request.RetainedCaseId)
        return Results.BadRequest(new { error = "Choose a different current case to retain." });
    try
    {
        var actor = http.User.FindFirstValue(ClaimTypes.Name) ?? "authorised user";
        return await store.SupersedeAsync(id, request.Version, request.RetainedCaseId, request.RetainedVersion, actor, ct)
            ? Results.Ok(new { id, status = "superseded" })
            : Results.Conflict(new { error = "A case changed or no longer exists; review the cases before retrying." });
    }
    catch (InvalidOperationException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
}).RequireAuthorization();

app.MapPost("/api/cases/{id}/investigate", async (string id, VersionRequest request, HttpContext http, ICaseStore store,
    InvestigationQueue queue, CancellationToken ct) =>
{
    if (!ValidMutation(http)) return Results.BadRequest(new { error = "Expected same-origin JSON and X-SupplyGuard-Request: 1." });
    var item = await store.GetAsync(id, ct);
    if (item is null) return Results.NotFound();
    if (item.Version != request.Version) return Results.Conflict(new { error = "Case version changed.", current = item });
    if (!SupplyRules.CanStartInvestigation(item)) return Results.Conflict(new { error = "Case is not ready for investigation.", current = item });
    if (!CurrentCaseEvidence(item)) return Results.Conflict(new { error = "Case stock evidence has an invalid future timestamp." });
    var reassessment = item.Approval?.RequiresReassessment == true;
    var next = item with
    {
        Status = "investigating", Version = item.Version + 1, UpdatedAt = DateTimeOffset.UtcNow, Error = null,
        Specialists = item.Specialists.Select(s => new SpecialistInfo(s.Name, "notReported",
            "Per-specialist progress is not reported until the investigation completes.", "Not recorded")).ToArray(),
        Metrics = new MetricsInfo(0, 0, 0, 0, 0),
        Activity = item.Activity.Append(new ActivityInfo(DateTimeOffset.UtcNow, "Workflow", "started",
            reassessment ? "Reassessment started using the existing evidence." : "Bounded investigation started.")).ToArray()
    };
    var isReplay = builder.Environment.IsDevelopment() && profile == "Replay";
    var backend = isReplay ? WorkflowBackendRouting.Legacy : WorkflowBackendRouting.SelectNewBackend(builder.Configuration);
    if (!await store.ReplaceAsync(next, item.Version, ct,
            isReplay ? null : new WorkflowSignal("start", next.Version, $"{id}-{next.Version}", backend)))
        return Results.Conflict(new { error = "Case version changed." });
    if (isReplay) await queue.EnqueueAsync(id, ct);
    return Results.Accepted($"/api/cases/{id}", new { id });
}).RequireAuthorization();

app.MapPost("/api/cases/{id}/decision", async (string id, DecisionRequest request, HttpContext http, ICaseStore store, CancellationToken ct) =>
{
    if (!ValidMutation(http)) return Results.BadRequest(new { error = "Expected same-origin JSON and X-SupplyGuard-Request: 1." });
    if (string.IsNullOrWhiteSpace(request.Note) || request.Note.Length > 500)
        return Results.BadRequest(new { error = "Decision note is required and must be 500 characters or fewer." });
    if (request.Decision is not ("approve" or "reject")) return Results.BadRequest(new { error = "Decision must be approve or reject." });
    var item = await store.GetAsync(id, ct);
    if (item is null) return Results.NotFound();
    if (item.Version != request.Version) return Results.Conflict(new { error = "Case version changed.", current = item });
    if (!CurrentCaseEvidence(item)) return Results.Conflict(new { error = "Case stock evidence has an invalid future timestamp." });
    if (item.Proposal is not { } proposal || proposal.Hash != request.ProposalHash)
        return Results.Conflict(new { error = "Proposal is missing or was changed.", current = item });
    if (item.Status != "awaitingApproval" || item.Approval?.Status != "pending")
        return Results.Conflict(new { error = "Case is not awaiting a decision.", current = item });
    if (item.Approval.RequiresReassessment)
        return Results.Conflict(new { error = "Reassess this reopened case using its existing evidence before recording a decision.", current = item });
    var approved = request.Decision == "approve";
    var now = DateTimeOffset.UtcNow;
    var next = item with
    {
        Version = item.Version + 1, UpdatedAt = now, Status = approved ? "approved" : "rejected",
        Approval = new ApprovalInfo(approved ? "approved" : "rejected", http.User.FindFirstValue(ClaimTypes.Name) ?? "authorised user", now, request.Note),
        Activity = item.Activity.Append(new ActivityInfo(now, "Authorised user", "decision", $"Proposal {request.Decision}d; no external action was taken.")).ToArray()
    };
    var replay = builder.Environment.IsDevelopment() && profile == "Replay";
    var workflowInstanceId = $"{id}-{proposal.Version - 1}";
    var owner = replay ? null : await store.GetWorkflowOwnerAsync(workflowInstanceId, ct);
    return await store.ReplaceAsync(next, item.Version, ct,
        replay ? null : new WorkflowSignal(request.Decision, next.Version, workflowInstanceId, owner?.Backend ?? WorkflowBackendRouting.Legacy))
        ? Results.Ok(next) : Results.Conflict(new { error = "Case changed while saving decision." });
}).RequireAuthorization();

app.MapPost("/api/cases/{id}/reopen-review", async (string id, VersionRequest request, HttpContext http,
    ICaseStore store, CancellationToken ct) =>
{
    if (!ValidMutation(http)) return Results.BadRequest(new { error = "Expected same-origin JSON and X-SupplyGuard-Request: 1." });
    var item = await store.GetAsync(id, ct);
    if (item is null) return Results.NotFound();
    if (item.Version != request.Version) return Results.Conflict(new { error = "Case version changed.", current = item });
    if (item.Status != "expired" || item.Approval?.Status != "expired" ||
        item.Proposal is not { } proposal || proposal.ExpiresAt > DateTimeOffset.UtcNow || item.Receipt is not null)
        return Results.Conflict(new { error = "Only an expired, unexecuted proposal can be reopened.", current = item });
    var actor = http.User.FindFirstValue(ClaimTypes.Name) ?? "authorised user";
    var next = SupplyRules.ReopenExpiredForReview(item, DateTimeOffset.UtcNow, actor);
    return await store.ReplaceAsync(next, item.Version, ct)
        ? Results.Ok(next) : Results.Conflict(new { error = "Case changed while reopening review." });
}).RequireAuthorization();

app.MapPost("/internal/workflows/{id}/start", async (string id, VersionRequest request, HttpContext http,
    ICaseStore store, ISourceReleaseStore sources, IConfiguration config, CancellationToken ct) =>
{
    var backend = WorkflowBackendRouting.GetFunctionBackend(http.User, config);
    if (backend is null) return Results.Forbid();
    var item = await store.GetAsync(id, ct);
    if (item is null || item.Version != request.Version || item.Status != "investigating")
        return Results.Conflict(new { error = "Workflow start is stale or case is not investigating." });
    if (!await IsWorkflowOwner(store, id, request.Version, backend, config, app.Logger, ct)) return Results.Forbid();
    if (item.Evidence.Count == 0) return Results.Conflict(new { error = "Case has no persisted source evidence." });
    var reference = item.Evidence[0].Id;
    if (!reference.StartsWith("release-", StringComparison.Ordinal)) return Results.Conflict(new { error = "Case has an invalid ADLS source release reference." });
    var source = await sources.LoadAsync(item.Scenario, reference["release-".Length..], ct);
    return source is null ? Results.Conflict(new { error = "Persisted source release was not found." }) : Results.Ok(source);
}).RequireAuthorization(new AuthorizeAttribute { AuthenticationSchemes = "FunctionBearer" });

app.MapPost("/internal/workflows/{id}/complete", async (string id, WorkflowCompletion request, HttpContext http,
    ICaseStore store, ISourceReleaseStore sources, CaseInvestigator investigator, IConfiguration config, CancellationToken ct) =>
{
    var backend = WorkflowBackendRouting.GetFunctionBackend(http.User, config);
    if (backend is null) return Results.Forbid();
    var item = await store.GetAsync(id, ct);
    if (item is null || item.Version != request.Version || item.Status != "investigating" || item.Evidence.Count == 0)
        return Results.Conflict(new { error = "Workflow result is stale." });
    if (!await IsWorkflowOwner(store, id, request.Version, backend, config, app.Logger, ct)) return Results.Forbid();
    var reference = item.Evidence[0].Id;
    if (!reference.StartsWith("release-", StringComparison.Ordinal)) return Results.Conflict(new { error = "Case has an invalid ADLS source release reference." });
    var source = await sources.LoadAsync(item.Scenario, reference["release-".Length..], ct);
    if (source is null || source.Hash != request.SourceHash)
        return Results.Conflict(new { error = "Workflow source fingerprint changed." });
    var completed = await investigator.CompleteAsync(id, request.Version, source, request.Output,
        request.Metrics, ct, legacyCompletion: backend == WorkflowBackendRouting.Legacy);
    return Results.Ok(completed);
}).RequireAuthorization(new AuthorizeAttribute { AuthenticationSchemes = "FunctionBearer" });

app.MapPost("/internal/workflows/{id}/fail", async (string id, VersionRequest request, HttpContext http,
    ICaseStore store, IConfiguration config, CancellationToken ct) =>
{
    var backend = WorkflowBackendRouting.GetFunctionBackend(http.User, config);
    if (backend is null) return Results.Forbid();
    var item = await store.GetAsync(id, ct);
    if (item is null || item.Version != request.Version || item.Status != "investigating") return Results.Conflict();
    if (!await IsWorkflowOwner(store, id, request.Version, backend, config, app.Logger, ct)) return Results.Forbid();
    var now = DateTimeOffset.UtcNow;
    var next = item with
    {
        Status = "failed", Version = item.Version + 1, UpdatedAt = now,
        Error = "Durable investigation activity failed; no recommendation or action was generated.",
        Specialists = item.Specialists.Select(s => new SpecialistInfo(s.Name, "notReported",
            "Per-specialist activity was not retained for this failed investigation.", "Not recorded")).ToArray(),
        Activity = item.Activity.Append(new ActivityInfo(now, "Workflow", "error", "Durable investigation failed; no external action was taken.")).ToArray()
    };
    return await store.ReplaceAsync(next, item.Version, ct) ? Results.Ok() : Results.Conflict();
}).RequireAuthorization(new AuthorizeAttribute { AuthenticationSchemes = "FunctionBearer" });

app.MapPost("/internal/workflows/{id}/expire", async (string id,
    [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] WorkflowExpiryRequest? request, HttpContext http, ICaseStore store,
    IConfiguration config, CancellationToken ct) =>
{
    var backend = WorkflowBackendRouting.GetFunctionBackend(http.User, config);
    if (backend is null) return Results.Forbid();
    var item = await store.GetAsync(id, ct);
    if (item is null) return Results.NotFound();
    var startVersion = request?.Version ?? (item.Proposal is { } proposal ? proposal.Version - 1 : (int?)null);
    if (startVersion is null) return Results.Ok();
    if (startVersion < 0) return Results.BadRequest();
    if (request?.Version is null)
    {
        if (backend != WorkflowBackendRouting.Legacy) return Results.Forbid();
        app.Logger.LogWarning("Legacy workflow expiry for case {CaseId} did not provide an instance version.", id);
    }
    if (!await IsWorkflowOwner(store, id, startVersion.Value, backend, config, app.Logger, ct)) return Results.Forbid();
    app.Logger.LogInformation("Ignored legacy expiry callback for case {CaseId}; human review no longer expires.", id);
    return Results.Ok();
}).RequireAuthorization(new AuthorizeAttribute { AuthenticationSchemes = "FunctionBearer" });

app.MapPost("/api/cases/{id}/invalidate", async (string id, VersionRequest request, HttpContext http, ICaseStore store,
    IEvidenceStore evidence, ISourceReleaseStore sources, IOperationalDataSource operationalData, CancellationToken ct) =>
{
    if (!ValidMutation(http)) return Results.BadRequest(new { error = "Expected same-origin JSON and X-SupplyGuard-Request: 1." });
    var item = await store.GetAsync(id, ct);
    if (item is null) return Results.NotFound();
    if (item.Version != request.Version) return Results.Conflict(new { error = "Case version changed.", current = item });
    if (item.Status == "superseded") return Results.Conflict(new { error = "Superseded cases remain in history and cannot be refreshed.", current = item });
    if (item.Receipt is not null) return Results.Conflict(new { error = "A simulated receipt is final and cannot be invalidated." });
    var now = DateTimeOffset.UtcNow;
    SourceRelease refreshedSource;
    OperationalSnapshot snapshot;
    ScenarioInfo selectedScenario;
    var priceShock = item.Evidence.Any(evidence =>
        evidence.Id.StartsWith($"release-{FabricScenarioData.PriceShockReleasePrefix}", StringComparison.Ordinal));
    try
    {
        snapshot = await operationalData.LoadAsync(ct);
        if (!snapshot.MatchesRelease(request.DatasetReleaseId))
            return Results.Conflict(new { error = "The dataset changed or was not specified. Refresh the workspace before refreshing case evidence." });
        var scenario = snapshot.Dataset is null ? item.Scenario : FabricScenarioData.ScenarioId;
        if (!snapshot.Scenarios.Any(x => x.Id == scenario) || !snapshot.Medicines.Any(x => x.Id == item.Product.Code))
            return Results.Conflict(new { error = "The configured data source cannot refresh this case. Its original evidence remains unchanged." });
        selectedScenario = priceShock
            ? FabricScenarioData.PriceShockScenario
            : snapshot.Scenarios.Single(x => x.Id == scenario);
        refreshedSource = priceShock && snapshot.Dataset is not null
            ? snapshot.Dataset.CreatePriceShockSource(item.Product.Code, now.AddMilliseconds(1))
            : snapshot.CreateSource(scenario, item.Product.Code, now.AddMilliseconds(1));
        await sources.PublishAsync(refreshedSource, ct);
        await evidence.StoreReleaseAsync(refreshedSource, ct);
    }
    catch (Exception ex) when (ex is not OperationCanceledException)
    {
        app.Logger.LogError(ex, "Operational source republication failed for case {CaseId}.", id);
        return Results.Problem("Operational source publication failed; existing case evidence remains unchanged.",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
    var next = item with
    {
        Version = item.Version + 1, UpdatedAt = now, Status = "open", Evidence = refreshedSource.Evidence,
        Product = refreshedSource.Product, Stock = refreshedSource.Stock, Scenario = refreshedSource.Scenario,
        Title = $"{selectedScenario.Name}: {refreshedSource.Product.Name}",
        Forecast = null, Criticality = null, Candidates = [], Allocation = [], Communication = null, Proposal = null,
        Approval = new ApprovalInfo("notRequested", null, null, "Evidence invalidated; prior proposal is no longer executable."),
        Receipt = null, Error = null,
        Specialists = item.Specialists.Select(s => new SpecialistInfo(s.Name, "queued", "Evidence invalidated; rerun required.")).ToArray(),
        Metrics = new MetricsInfo(0, 0, 0, 0, 0),
        Activity = item.Activity.Append(new ActivityInfo(now, "Authorised user", "evidence", "Evidence fingerprint changed; approval and any prior proposal invalidated.")).ToArray()
    };
    return await store.ReplaceAsync(next, item.Version, ct) ? Results.Ok(next) : Results.Conflict(new { error = "Case changed while invalidating evidence." });
}).RequireAuthorization();

app.MapPost("/api/cases/{id}/execute", async (string id, ExecuteRequest request, HttpContext http, ICaseStore store, CancellationToken ct) =>
{
    if (!ValidMutation(http)) return Results.BadRequest(new { error = "Expected same-origin JSON and X-SupplyGuard-Request: 1." });
    var item = await store.GetAsync(id, ct);
    if (item is null) return Results.NotFound();
    if (item.Receipt is not null)
        return item.Proposal?.Hash == request.ProposalHash &&
               (request.Version == item.Proposal.Version + 1 || request.Version == item.Version)
            ? Results.Ok(item)
            : Results.Conflict(new { error = "Receipt already exists for a different execution request.", current = item });
    if (!CurrentCaseEvidence(item)) return Results.Conflict(new { error = "Case stock evidence has an invalid future timestamp." });
    if (item.Version != request.Version) return Results.Conflict(new { error = "Case version changed.", current = item });
    if (!SupplyRules.CanExecute(item, request.Version, request.ProposalHash, DateTimeOffset.UtcNow))
        return Results.Conflict(new { error = "Approval, proposal, source evidence or allocation is stale; no action was simulated.", current = item });
    var now = DateTimeOffset.UtcNow;
    var receipt = new ReceiptInfo($"sim-{Guid.NewGuid():N}", now, true);
    var next = item with
    {
        Version = item.Version + 1, UpdatedAt = now, Status = "simulated", Receipt = receipt,
        Activity = item.Activity.Append(new ActivityInfo(now, "Simulator", "receipt", "Simulation receipt recorded. No supplier, inventory or external system was written.")).ToArray()
    };
    return await store.ReplaceAsync(next, item.Version, ct) ? Results.Ok(next) : Results.Conflict(new { error = "Case changed during simulation." });
}).RequireAuthorization();

app.MapGet("/api/cases/{id}/evidence", async (string id, ICaseStore store, CancellationToken ct) =>
{
    var item = await store.GetAsync(id, ct);
    return item is null ? Results.NotFound() : Results.Ok(new { caseId = item.Id, version = item.Version, isSynthetic = true, source = item.Evidence, facts = new { item.Product, item.Stock, item.Forecast, item.Criticality, item.Candidates, item.Allocation, item.Communication }, trace = item.Activity, metrics = item.Metrics, proposal = item.Proposal, approval = item.Approval, receipt = item.Receipt });
}).RequireAuthorization();
app.MapGet("/api/architecture.svg", (IWebHostEnvironment env) =>
{
    var deployed = env.WebRootPath is null ? null : Path.Combine(env.WebRootPath, "architecture.svg");
    if (deployed is not null && File.Exists(deployed)) return Results.File(deployed, "image/svg+xml");
    var source = Path.GetFullPath(Path.Combine(env.ContentRootPath, "..", "..", "docs", "architecture", "supplyguard-architecture.svg"));
    return File.Exists(source) ? Results.File(source, "image/svg+xml") : Results.NotFound();
}).RequireAuthorization();
app.MapGet("/auth/login", (HttpContext http, FabricChat fabric) =>
{
    if (builder.Environment.IsDevelopment() && profile == "Replay") return Results.Ok(new { profile = "Development + Replay" });
    var properties = new OpenIdConnectChallengeProperties { RedirectUri = "/" };
    if (http.Request.Query["fabric"] == "true" && fabric.Configured)
        properties.Scope = ["openid", "profile", "offline_access", .. FabricChat.Scopes];
    return Results.Challenge(properties,
        new[] { OpenIdConnectDefaults.AuthenticationScheme });
}).AllowAnonymous();
app.MapPost("/auth/logout", (HttpContext http) =>
{
    if (!ValidMutation(http)) return Results.BadRequest(new { error = "Expected same-origin request." });
    return Results.SignOut(new Microsoft.AspNetCore.Authentication.AuthenticationProperties { RedirectUri = "/" },
        new[] { Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme });
}).RequireAuthorization();
app.MapFallbackToFile("index.html").AllowAnonymous();
app.Run();

static bool CurrentCaseEvidence(SupplyCase item) =>
    SupplyRules.StockEvidenceIsUsable(item.Scenario, item.Stock.ObservedAt, DateTimeOffset.UtcNow);

static bool IsAllowed(ClaimsPrincipal user, IConfiguration configuration)
{
    static string? Find(ClaimsPrincipal p, params string[] names) =>
        p.Claims.FirstOrDefault(c => names.Contains(c.Type, StringComparer.OrdinalIgnoreCase))?.Value;
    return string.Equals(Find(user, "oid", "http://schemas.microsoft.com/identity/claims/objectidentifier"),
               configuration["Authentication:AllowedUserObjectId"], StringComparison.OrdinalIgnoreCase) &&
           string.Equals(Find(user, "tid", "http://schemas.microsoft.com/identity/claims/tenantid"),
               configuration["Authentication:TenantId"], StringComparison.OrdinalIgnoreCase);
}

static async Task<bool> IsWorkflowOwner(ICaseStore store, string caseId, int startVersion, string backend,
    IConfiguration configuration, ILogger logger, CancellationToken ct)
{
    var owner = await store.GetWorkflowOwnerAsync($"{caseId}-{startVersion}", ct);
    var allowUnmappedLegacy = WorkflowBackendRouting.AllowsUnmappedLegacy(configuration);
    if (owner is null && backend == WorkflowBackendRouting.Legacy)
        logger.LogWarning("Legacy workflow callback for case {CaseId} version {Version} has no recorded owner.",
            caseId, startVersion);
    return WorkflowOwnership.IsBackendOwner(owner, caseId, startVersion, backend, allowUnmappedLegacy);
}

static bool ValidMutation(HttpContext context)
{
    if (context.Request.Headers["X-SupplyGuard-Request"] != "1") return false;
    if (!context.Request.HasJsonContentType()) return false;
    if (context.Request.Headers["Origin"].Count > 0)
    {
        if (!Uri.TryCreate(context.Request.Headers["Origin"], UriKind.Absolute, out var origin) ||
            !string.Equals(origin.Authority, context.Request.Host.Value, StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(origin.Scheme, context.Request.Scheme, StringComparison.OrdinalIgnoreCase)) return false;
    }
    return true;
}
