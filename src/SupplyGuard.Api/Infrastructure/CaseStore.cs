using System.Text.Json;
using System.Text.Json.Serialization;
using System.Security.Claims;
using Microsoft.Data.SqlClient;
using SupplyGuard.Core;

namespace SupplyGuard.Api.Infrastructure;

public interface ICaseStore
{
    Task InitializeAsync(CancellationToken ct);
    Task<IReadOnlyList<SupplyCase>> ListAsync(CancellationToken ct);
    Task<SupplyCase?> GetAsync(string id, CancellationToken ct);
    Task<WorkflowInstanceOwner?> GetWorkflowOwnerAsync(string instanceId, CancellationToken ct);
    Task<bool> InsertAsync(SupplyCase item, CancellationToken ct);
    Task<bool> ReplaceAsync(SupplyCase item, int expectedVersion, CancellationToken ct, WorkflowSignal? signal = null);
    Task<bool> SupersedeAsync(string id, int version, string retainedId, int retainedVersion, string actor, CancellationToken ct);
    Task<IReadOnlyList<WorkflowOutboxMessage>> PendingOutboxAsync(CancellationToken ct);
    Task MarkOutboxDeliveredAsync(string id, string? error, CancellationToken ct);
    Task<bool> IsReadyAsync(CancellationToken ct);
}

public sealed record WorkflowSignal(string Event, int Version, string InstanceId, string Backend = "legacy");
public sealed record WorkflowInstanceOwner(string InstanceId, string CaseId, int StartVersion, string Backend);
public sealed record WorkflowOutboxMessage(string Id, string CaseId, string Event, int Version, string InstanceId,
    string? OwnerCaseId = null, string? Backend = null, int? OwnerStartVersion = null);

public static class WorkflowOwnership
{
    public static bool IsLegacyOwner(WorkflowInstanceOwner? owner, string caseId, int startVersion) =>
        IsBackendOwner(owner, caseId, startVersion, "legacy", allowUnmappedLegacy: true);

    public static bool IsBackendOwner(WorkflowInstanceOwner? owner, string caseId, int startVersion,
        string backend, bool allowUnmappedLegacy = false) =>
        (owner is null && backend == "legacy" && allowUnmappedLegacy) ||
        (owner is not null && owner.InstanceId == $"{caseId}-{startVersion}" &&
         owner.CaseId == caseId && owner.StartVersion == startVersion && owner.Backend == backend);
}

public static class WorkflowBackendRouting
{
    public const string Legacy = "legacy";
    public const string Scheduler = "scheduler";
    public static bool IsSchedulerEnabled(IConfiguration configuration) =>
        configuration.GetValue<bool>("Workflow:SchedulerEnabled") &&
        configuration.GetValue<bool>("Workflow:SchedulerOwnershipReconciled");
    public static bool AllowsUnmappedLegacy(IConfiguration configuration) =>
        !configuration.GetValue<bool>("Workflow:SchedulerEnabled");

    public static string SelectNewBackend(IConfiguration configuration)
    {
        var backend = configuration["Workflow:StartBackend"] ?? Legacy;
        if (backend == Legacy) return backend;
        if (backend != Scheduler || !IsSchedulerEnabled(configuration) ||
            !Guid.TryParse(configuration["Workflow:SchedulerFunctionIdentityObjectId"], out _))
            throw new InvalidOperationException("The selected workflow backend is not explicitly enabled.");
        _ = GetEndpoint(configuration, backend);
        return backend;
    }

    public static (string Url, string Audience) GetEndpoint(IConfiguration configuration, string backend)
    {
        if (backend == Scheduler && !IsSchedulerEnabled(configuration))
            throw new InvalidOperationException("The Scheduler backend is not enabled.");
        var urlKey = backend switch
        {
            Legacy => "Workflow:FunctionUrl",
            Scheduler => "Workflow:SchedulerFunctionUrl",
            _ => throw new InvalidOperationException("Unknown workflow backend.")
        };
        var audienceKey = backend switch
        {
            Legacy => "Workflow:FunctionAudience",
            Scheduler => "Workflow:SchedulerFunctionAudience",
            _ => throw new InvalidOperationException("Unknown workflow backend.")
        };
        var url = configuration[urlKey]?.TrimEnd('/');
        var audience = configuration[audienceKey];
        if (!Uri.TryCreate(url, UriKind.Absolute, out var address) || address.Scheme != Uri.UriSchemeHttps ||
            string.IsNullOrWhiteSpace(audience))
            throw new InvalidOperationException($"{urlKey} and {audienceKey} are required HTTPS workflow routing settings.");
        return (url, audience);
    }

    public static string? GetFunctionBackend(ClaimsPrincipal user, IConfiguration configuration)
    {
        static string? Find(ClaimsPrincipal principal, params string[] names) =>
            principal.Claims.FirstOrDefault(c => names.Contains(c.Type, StringComparer.OrdinalIgnoreCase))?.Value;
        var tenant = Find(user, "tid", "http://schemas.microsoft.com/identity/claims/tenantid");
        if (!string.Equals(tenant, configuration["Authentication:TenantId"], StringComparison.OrdinalIgnoreCase))
            return null;
        var objectId = Find(user, "oid", "http://schemas.microsoft.com/identity/claims/objectidentifier");
        if (string.Equals(objectId, configuration["Workflow:FunctionIdentityObjectId"], StringComparison.OrdinalIgnoreCase))
            return Legacy;
        if (IsSchedulerEnabled(configuration) &&
            !string.IsNullOrWhiteSpace(configuration["Workflow:SchedulerFunctionIdentityObjectId"]) &&
            string.Equals(objectId, configuration["Workflow:SchedulerFunctionIdentityObjectId"], StringComparison.OrdinalIgnoreCase))
            return Scheduler;
        return null;
    }
}

public sealed class ReplayFileCaseStore(IConfiguration config, IWebHostEnvironment environment) : ICaseStore
{
    private readonly string _path = Path.GetFullPath(config["Replay:DataPath"] ?? Path.Combine(environment.ContentRootPath, "App_Data", "supplyguard.json"));
    private readonly SemaphoreSlim _mutex = new(1, 1);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<IReadOnlyList<SupplyCase>> ListAsync(CancellationToken ct)
    {
        await _mutex.WaitAsync(ct);
        try { return (await ReadAsync(ct)).OrderByDescending(c => c.UpdatedAt).ToArray(); }
        finally { _mutex.Release(); }
    }
    public async Task<SupplyCase?> GetAsync(string id, CancellationToken ct)
    {
        await _mutex.WaitAsync(ct);
        try { return (await ReadAsync(ct)).FirstOrDefault(c => c.Id == id); }
        finally { _mutex.Release(); }
    }
    public Task<WorkflowInstanceOwner?> GetWorkflowOwnerAsync(string instanceId, CancellationToken ct) =>
        Task.FromResult<WorkflowInstanceOwner?>(null);
    public async Task<bool> InsertAsync(SupplyCase item, CancellationToken ct)
    {
        await _mutex.WaitAsync(ct);
        try
        {
            var cases = await ReadAsync(ct);
            if (cases.Any(c => c.Id == item.Id || (SupplyRules.IsCurrentCase(item) && SupplyRules.IsCurrentCase(c) &&
                string.Equals(c.Product.Code, item.Product.Code, StringComparison.OrdinalIgnoreCase)))) return false;
            cases.Add(item);
            await WriteAsync(cases, ct);
            return true;
        }
        finally { _mutex.Release(); }
    }
    public async Task<bool> ReplaceAsync(SupplyCase item, int expectedVersion, CancellationToken ct, WorkflowSignal? signal = null)
    {
        await _mutex.WaitAsync(ct);
        try
        {
            var cases = await ReadAsync(ct);
            var index = cases.FindIndex(c => c.Id == item.Id);
            if (index < 0 || cases[index].Version != expectedVersion || item.Version != expectedVersion + 1 ||
                (SupplyRules.IsCurrentCase(item) && cases.Any(c => c.Id != item.Id && SupplyRules.IsCurrentCase(c) &&
                    string.Equals(c.Product.Code, item.Product.Code, StringComparison.OrdinalIgnoreCase)))) return false;
            cases[index] = item;
            await WriteAsync(cases, ct);
            return true;
        }
        finally { _mutex.Release(); }
    }
    public async Task<bool> SupersedeAsync(string id, int version, string retainedId, int retainedVersion, string actor, CancellationToken ct)
    {
        await _mutex.WaitAsync(ct);
        try
        {
            var cases = await ReadAsync(ct);
            var index = cases.FindIndex(c => c.Id == id && c.Version == version);
            var retained = cases.FirstOrDefault(c => c.Id == retainedId && c.Version == retainedVersion);
            if (index < 0 || retained is null) return false;
            cases[index] = SupplyRules.SupersedeCase(cases[index], retained, DateTimeOffset.UtcNow, actor);
            await WriteAsync(cases, ct);
            return true;
        }
        finally { _mutex.Release(); }
    }
    public Task<IReadOnlyList<WorkflowOutboxMessage>> PendingOutboxAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<WorkflowOutboxMessage>>([]);
    public Task MarkOutboxDeliveredAsync(string id, string? error, CancellationToken ct) => Task.CompletedTask;
    public Task<bool> IsReadyAsync(CancellationToken ct) => Task.FromResult(true);
    public Task InitializeAsync(CancellationToken ct) => Task.CompletedTask;
    private async Task<List<SupplyCase>> ReadAsync(CancellationToken ct)
    {
        if (!File.Exists(_path)) return [];
        await using var stream = File.OpenRead(_path);
        return await JsonSerializer.DeserializeAsync<List<SupplyCase>>(stream, Json, ct) ?? [];
    }
    private async Task WriteAsync(List<SupplyCase> cases, CancellationToken ct)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        var temporary = _path + ".next";
        await using (var stream = File.Create(temporary))
            await JsonSerializer.SerializeAsync(stream, cases, Json, ct);
        File.Move(temporary, _path, true);
    }
}

public sealed class SqlCaseStore : ICaseStore
{
    private readonly IConfiguration config;
    private readonly ILogger<SqlCaseStore> logger;
    private readonly Func<SqlConnection> createConnection;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public SqlCaseStore(IConfiguration config, ILogger<SqlCaseStore> logger)
    {
        this.config = config;
        this.logger = logger;
        var connectionString = ValidateConnectionString(config.GetConnectionString("SupplyGuard"));
        createConnection = () => new SqlConnection(connectionString);
    }

    internal SqlCaseStore(IConfiguration config, ILogger<SqlCaseStore> logger, Func<SqlConnection> createConnection)
    {
        this.config = config;
        this.logger = logger;
        this.createConnection = createConnection;
    }
    private static string ValidateConnectionString(string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("ConnectionStrings:SupplyGuard is required in Azure.");
        var settings = new SqlConnectionStringBuilder(connectionString);
        if (!settings.Encrypt ||
            settings.Authentication is not (SqlAuthenticationMethod.ActiveDirectoryDefault or SqlAuthenticationMethod.ActiveDirectoryManagedIdentity))
            throw new InvalidOperationException("Azure SQL must use encrypted connections and Microsoft Entra managed-identity authentication.");
        return settings.ConnectionString;
    }
    private int _schemaReady;
    public async Task InitializeAsync(CancellationToken ct)
    {
        await using var connection = createConnection();
        for (var attempt = 1; ; attempt++)
        {
            try { await connection.OpenAsync(ct); break; }
            catch (SqlException ex) when (attempt < 3 && ex.InnerException is IOException
                { InnerException: System.Net.Sockets.SocketException
                    { SocketErrorCode: System.Net.Sockets.SocketError.ConnectionReset } })
            {
                logger.LogWarning(ex, "SQL startup connection reset on attempt {Attempt}; retrying before readiness.", attempt);
                SqlConnection.ClearPool(connection);
                await Task.Delay(TimeSpan.FromSeconds(5 * attempt), ct);
            }
        }
        await EnsureSchemaAsync(connection, ct);
        if (config.GetValue<bool>("Sql:ProvisionContainedIdentity"))
        {
            var token = await new Azure.Identity.ManagedIdentityCredential(Azure.Identity.ManagedIdentityId.SystemAssigned).GetTokenAsync(
                new Azure.Core.TokenRequestContext(["https://database.windows.net/.default"]), ct);
            var identityToken = new Microsoft.IdentityModel.JsonWebTokens.JsonWebToken(token.Token);
            var clientId = Guid.Parse(identityToken.GetClaim("appid").Value);
            var sid = Convert.ToHexString(clientId.ToByteArray());
            await using var bootstrap = new SqlCommand($"""
                IF DATABASE_PRINCIPAL_ID(N'supplyguard-runtime') IS NULL
                  CREATE USER [supplyguard-runtime] WITH SID = 0x{sid}, TYPE = E;
                GRANT CONNECT TO [supplyguard-runtime];
                ALTER ROLE db_datareader ADD MEMBER [supplyguard-runtime];
                ALTER ROLE db_datawriter ADD MEMBER [supplyguard-runtime];
                ALTER ROLE db_ddladmin ADD MEMBER [supplyguard-runtime];
                """, connection);
            await bootstrap.ExecuteNonQueryAsync(ct);
        }
    }
    private async Task EnsureSchemaAsync(SqlConnection connection, CancellationToken ct)
    {
        if (Volatile.Read(ref _schemaReady) == 1) return;
        await using var command = new SqlCommand("""
            IF OBJECT_ID(N'dbo.SupplyCases', N'U') IS NULL
            BEGIN
              CREATE TABLE dbo.SupplyCases(
                Id nvarchar(64) NOT NULL PRIMARY KEY,
                Version int NOT NULL,
                UpdatedAt datetime2 NOT NULL,
                Payload nvarchar(max) NOT NULL,
                RowVersion rowversion NOT NULL
              );
              CREATE INDEX IX_SupplyCases_UpdatedAt ON dbo.SupplyCases(UpdatedAt DESC);
            END
            IF OBJECT_ID(N'dbo.SupplyGuardOutbox', N'U') IS NULL
            BEGIN
              CREATE TABLE dbo.SupplyGuardOutbox(
                Id uniqueidentifier NOT NULL PRIMARY KEY,
                CaseId nvarchar(64) NOT NULL,
                Event nvarchar(16) NOT NULL,
                Version int NOT NULL,
                InstanceId nvarchar(160) NOT NULL,
                CreatedAt datetime2 NOT NULL,
                DeliveredAt datetime2 NULL,
                Attempts int NOT NULL DEFAULT 0,
                LastError nvarchar(500) NULL
              );
              CREATE INDEX IX_SupplyGuardOutbox_Pending ON dbo.SupplyGuardOutbox(DeliveredAt, CreatedAt);
            END
            IF COL_LENGTH(N'dbo.SupplyGuardOutbox', N'InstanceId') IS NULL
              ALTER TABLE dbo.SupplyGuardOutbox ADD InstanceId nvarchar(160) NOT NULL CONSTRAINT DF_SupplyGuardOutbox_InstanceId DEFAULT N'legacy';
            IF OBJECT_ID(N'dbo.SupplyGuardWorkflowInstances', N'U') IS NULL
            BEGIN
              BEGIN TRY
                CREATE TABLE dbo.SupplyGuardWorkflowInstances(
                  InstanceId nvarchar(160) NOT NULL PRIMARY KEY,
                  CaseId nvarchar(64) NOT NULL,
                  StartVersion int NOT NULL,
                  Backend nvarchar(16) NOT NULL,
                  CreatedAt datetime2 NOT NULL,
                  CONSTRAINT CK_SupplyGuardWorkflowInstances_Backend CHECK (Backend IN (N'legacy', N'scheduler'))
                );
              END TRY
              BEGIN CATCH
                IF ERROR_NUMBER() <> 2714 OR OBJECT_ID(N'dbo.SupplyGuardWorkflowInstances', N'U') IS NULL
                  THROW;
              END CATCH
            END
            """, connection);
        await command.ExecuteNonQueryAsync(ct);
        Volatile.Write(ref _schemaReady, 1);
    }
    public async Task<IReadOnlyList<SupplyCase>> ListAsync(CancellationToken ct)
    {
        await using var connection = createConnection();
        await connection.OpenAsync(ct);
        await EnsureSchemaAsync(connection, ct);
        await using var command = new SqlCommand("SELECT Payload,RowVersion FROM dbo.SupplyCases ORDER BY UpdatedAt DESC", connection);
        await using var reader = await command.ExecuteReaderAsync(ct);
        var result = new List<SupplyCase>();
        while (await reader.ReadAsync(ct))
            result.Add(JsonSerializer.Deserialize<SupplyCase>(reader.GetString(0), Json)! with { RowVersionToken = reader.GetFieldValue<byte[]>(1) });
        return result;
    }
    public async Task<SupplyCase?> GetAsync(string id, CancellationToken ct)
    {
        await using var connection = createConnection();
        await connection.OpenAsync(ct);
        await EnsureSchemaAsync(connection, ct);
        await using var command = new SqlCommand("SELECT Payload,RowVersion FROM dbo.SupplyCases WHERE Id=@id", connection);
        command.Parameters.AddWithValue("@id", id);
        await using var reader = await command.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct)
            ? JsonSerializer.Deserialize<SupplyCase>(reader.GetString(0), Json)! with { RowVersionToken = reader.GetFieldValue<byte[]>(1) }
            : null;
    }
    public async Task<WorkflowInstanceOwner?> GetWorkflowOwnerAsync(string instanceId, CancellationToken ct)
    {
        await using var connection = createConnection();
        await connection.OpenAsync(ct);
        await EnsureSchemaAsync(connection, ct);
        await using var command = new SqlCommand("""
            SELECT InstanceId,CaseId,StartVersion,Backend
            FROM dbo.SupplyGuardWorkflowInstances WHERE InstanceId=@instanceId
            """, connection);
        command.Parameters.AddWithValue("@instanceId", instanceId);
        await using var reader = await command.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct)
            ? new WorkflowInstanceOwner(reader.GetString(0), reader.GetString(1), reader.GetInt32(2), reader.GetString(3))
            : null;
    }
    private static async Task<bool> HasCurrentDuplicateAsync(SqlConnection connection, SqlTransaction transaction, SupplyCase item, CancellationToken ct)
    {
        await using var command = new SqlCommand("""
            SELECT TOP (1) 1 FROM dbo.SupplyCases WITH (UPDLOCK,HOLDLOCK)
            WHERE Id <> @id AND UPPER(JSON_VALUE(Payload, '$.product.code')) = UPPER(@code)
              AND JSON_QUERY(Payload, '$.receipt') IS NULL
              AND LOWER(JSON_VALUE(Payload, '$.status')) NOT IN (N'superseded', N'simulated', N'rejected', N'completed', N'expired')
            """, connection, transaction);
        command.Parameters.AddWithValue("@id", item.Id);
        command.Parameters.AddWithValue("@code", item.Product.Code);
        return await command.ExecuteScalarAsync(ct) is not null;
    }
    public async Task<bool> InsertAsync(SupplyCase item, CancellationToken ct)
    {
        await using var connection = createConnection();
        await connection.OpenAsync(ct);
        await EnsureSchemaAsync(connection, ct);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(ct);
        if (SupplyRules.IsCurrentCase(item) && await HasCurrentDuplicateAsync(connection, transaction, item, ct))
        {
            await transaction.RollbackAsync(ct);
            return false;
        }
        await using var command = new SqlCommand("INSERT dbo.SupplyCases(Id,Version,UpdatedAt,Payload) VALUES(@id,@version,@updated,@payload)", connection, transaction);
        AddParameters(command, item);
        try { await command.ExecuteNonQueryAsync(ct); await transaction.CommitAsync(ct); return true; }
        catch (SqlException ex) when (ex.Number is 2601 or 2627) { return false; }
    }
    public async Task<bool> ReplaceAsync(SupplyCase item, int expectedVersion, CancellationToken ct, WorkflowSignal? signal = null)
    {
        if (signal is not null)
        {
            if (signal.Backend is not ("legacy" or "scheduler"))
                throw new InvalidOperationException("Unknown workflow backend.");
            if (signal.Version != item.Version)
                throw new InvalidOperationException("The workflow event must identify the new case version.");
            if (signal.Event == "start")
            {
                if (signal.InstanceId != $"{item.Id}-{item.Version}")
                    throw new InvalidOperationException("The workflow start must identify the new case version.");
                if (signal.Backend == "scheduler" && !WorkflowBackendRouting.IsSchedulerEnabled(config))
                    throw new InvalidOperationException("The Scheduler backend is not enabled.");
            }
            else if (signal.Event is not ("approve" or "reject") || item.Proposal is not { } proposal ||
                     signal.InstanceId != $"{item.Id}-{proposal.Version - 1}")
                throw new InvalidOperationException("The workflow decision must identify the proposal's investigation.");
        }
        await using var connection = createConnection();
        await connection.OpenAsync(ct);
        await EnsureSchemaAsync(connection, ct);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(ct);
        if (SupplyRules.IsCurrentCase(item) && await HasCurrentDuplicateAsync(connection, transaction, item, ct))
        {
            await transaction.RollbackAsync(ct);
            return false;
        }
        await using var command = new SqlCommand(
            "UPDATE dbo.SupplyCases SET Version=@version,UpdatedAt=@updated,Payload=@payload WHERE Id=@id AND Version=@expected AND RowVersion=@rowVersion", connection, transaction);
        AddParameters(command, item);
        command.Parameters.AddWithValue("@expected", expectedVersion);
        if (item.RowVersionToken is null) { await transaction.RollbackAsync(ct); return false; }
        command.Parameters.Add("@rowVersion", System.Data.SqlDbType.Timestamp, 8).Value = item.RowVersionToken;
        var changed = await command.ExecuteNonQueryAsync(ct);
        if (changed == 1 && signal is not null)
        {
            if (signal.Event == "start")
            {
                await using var owner = new SqlCommand("""
                    INSERT dbo.SupplyGuardWorkflowInstances(InstanceId,CaseId,StartVersion,Backend,CreatedAt)
                    VALUES(@instanceId,@caseId,@version,@backend,@createdAt)
                    """, connection, transaction);
                owner.Parameters.AddWithValue("@instanceId", signal.InstanceId);
                owner.Parameters.AddWithValue("@caseId", item.Id);
                owner.Parameters.AddWithValue("@version", signal.Version);
                owner.Parameters.AddWithValue("@backend", signal.Backend);
                owner.Parameters.AddWithValue("@createdAt", DateTime.UtcNow);
                await owner.ExecuteNonQueryAsync(ct);
            }
            else
            {
                await using var findOwner = new SqlCommand("""
                    SELECT InstanceId,CaseId,StartVersion,Backend
                    FROM dbo.SupplyGuardWorkflowInstances WITH (UPDLOCK,HOLDLOCK)
                    WHERE InstanceId=@instanceId
                    """, connection, transaction);
                findOwner.Parameters.AddWithValue("@instanceId", signal.InstanceId);
                await using var reader = await findOwner.ExecuteReaderAsync(ct);
                var existing = await reader.ReadAsync(ct)
                    ? new WorkflowInstanceOwner(reader.GetString(0), reader.GetString(1), reader.GetInt32(2), reader.GetString(3))
                    : null;
                if (!WorkflowOwnership.IsBackendOwner(existing, item.Id, item.Proposal!.Version - 1,
                    signal.Backend, allowUnmappedLegacy: WorkflowBackendRouting.AllowsUnmappedLegacy(config)))
                    throw new InvalidOperationException("The workflow decision is not owned by this case and selected backend.");
                if (existing is null)
                    logger.LogWarning("Legacy workflow decision for case {CaseId} has no recorded owner.", item.Id);
            }
            await using var outbox = new SqlCommand(
                "INSERT dbo.SupplyGuardOutbox(Id,CaseId,Event,Version,InstanceId,CreatedAt) VALUES(@outboxId,@caseId,@event,@signalVersion,@instanceId,@createdAt)",
                connection, transaction);
            outbox.Parameters.AddWithValue("@outboxId", Guid.NewGuid());
            outbox.Parameters.AddWithValue("@caseId", item.Id);
            outbox.Parameters.AddWithValue("@event", signal.Event);
            outbox.Parameters.AddWithValue("@signalVersion", signal.Version);
            outbox.Parameters.AddWithValue("@instanceId", signal.InstanceId);
            outbox.Parameters.AddWithValue("@createdAt", DateTime.UtcNow);
            await outbox.ExecuteNonQueryAsync(ct);
        }
        if (changed == 1) await transaction.CommitAsync(ct); else await transaction.RollbackAsync(ct);
        return changed == 1;
    }
    public async Task<bool> SupersedeAsync(string id, int version, string retainedId, int retainedVersion, string actor, CancellationToken ct)
    {
        await using var connection = createConnection();
        await connection.OpenAsync(ct);
        await EnsureSchemaAsync(connection, ct);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(ct);
        var records = new List<SupplyCase>();
        await using (var read = new SqlCommand("""
            SELECT Payload,RowVersion FROM dbo.SupplyCases WITH (UPDLOCK,HOLDLOCK)
            WHERE Id IN (@id,@retainedId) ORDER BY Id
            """, connection, transaction))
        {
            read.Parameters.AddWithValue("@id", id);
            read.Parameters.AddWithValue("@retainedId", retainedId);
            await using var reader = await read.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
                records.Add(JsonSerializer.Deserialize<SupplyCase>(reader.GetString(0), Json)! with { RowVersionToken = reader.GetFieldValue<byte[]>(1) });
        }
        var item = records.FirstOrDefault(c => c.Id == id && c.Version == version);
        var retained = records.FirstOrDefault(c => c.Id == retainedId && c.Version == retainedVersion);
        if (item is null || retained is null) { await transaction.RollbackAsync(ct); return false; }
        var next = SupplyRules.SupersedeCase(item, retained, DateTimeOffset.UtcNow, actor);
        await using var update = new SqlCommand(
            "UPDATE dbo.SupplyCases SET Version=@version,UpdatedAt=@updated,Payload=@payload WHERE Id=@id AND Version=@expected AND RowVersion=@rowVersion", connection, transaction);
        AddParameters(update, next);
        update.Parameters.AddWithValue("@expected", version);
        update.Parameters.Add("@rowVersion", System.Data.SqlDbType.Timestamp, 8).Value = item.RowVersionToken!;
        var changed = await update.ExecuteNonQueryAsync(ct);
        if (changed == 1) await transaction.CommitAsync(ct); else await transaction.RollbackAsync(ct);
        return changed == 1;
    }
    public async Task<IReadOnlyList<WorkflowOutboxMessage>> PendingOutboxAsync(CancellationToken ct)
    {
        await using var connection = createConnection();
        await connection.OpenAsync(ct);
        await EnsureSchemaAsync(connection, ct);
        await using var command = new SqlCommand("""
            SELECT TOP (20) o.Id,o.CaseId,o.Event,o.Version,o.InstanceId,i.CaseId,i.Backend,i.StartVersion
            FROM dbo.SupplyGuardOutbox o WITH (READPAST,UPDLOCK)
            LEFT JOIN dbo.SupplyGuardWorkflowInstances i ON i.InstanceId=o.InstanceId
            WHERE o.DeliveredAt IS NULL ORDER BY o.CreatedAt
            """, connection);
        await using var reader = await command.ExecuteReaderAsync(ct);
        var messages = new List<WorkflowOutboxMessage>();
        while (await reader.ReadAsync(ct))
            messages.Add(new WorkflowOutboxMessage(reader.GetGuid(0).ToString("N"), reader.GetString(1),
                reader.GetString(2), reader.GetInt32(3), reader.GetString(4),
                reader.IsDBNull(5) ? null : reader.GetString(5),
                reader.IsDBNull(6) ? null : reader.GetString(6),
                reader.IsDBNull(7) ? null : reader.GetInt32(7)));
        return messages;
    }
    public async Task MarkOutboxDeliveredAsync(string id, string? error, CancellationToken ct)
    {
        await using var connection = createConnection();
        await connection.OpenAsync(ct);
        await EnsureSchemaAsync(connection, ct);
        var delivered = error is null;
        await using var command = new SqlCommand(delivered
            ? "UPDATE dbo.SupplyGuardOutbox SET DeliveredAt=SYSUTCDATETIME(),Attempts=Attempts+1,LastError=NULL WHERE Id=@id"
            : "UPDATE dbo.SupplyGuardOutbox SET Attempts=Attempts+1,LastError=@error WHERE Id=@id", connection);
        command.Parameters.AddWithValue("@id", Guid.ParseExact(id, "N"));
        if (!delivered) command.Parameters.AddWithValue("@error", error!.Length > 500 ? error[..500] : error);
        await command.ExecuteNonQueryAsync(ct);
    }
    public async Task<bool> IsReadyAsync(CancellationToken ct)
    {
        await using var connection = createConnection();
        await connection.OpenAsync(ct);
        await using var command = new SqlCommand("""
            SELECT CASE WHEN OBJECT_ID(N'dbo.SupplyCases', N'U') IS NOT NULL
              AND OBJECT_ID(N'dbo.SupplyGuardOutbox', N'U') IS NOT NULL
              AND OBJECT_ID(N'dbo.SupplyGuardWorkflowInstances', N'U') IS NOT NULL THEN 1 ELSE 0 END
            """, connection);
        return Convert.ToInt32(await command.ExecuteScalarAsync(ct)) == 1;
    }
    private static void AddParameters(SqlCommand command, SupplyCase item)
    {
        command.Parameters.AddWithValue("@id", item.Id);
        command.Parameters.AddWithValue("@version", item.Version);
        command.Parameters.AddWithValue("@updated", item.UpdatedAt.UtcDateTime);
        command.Parameters.AddWithValue("@payload", JsonSerializer.Serialize(item, Json));
    }
}
