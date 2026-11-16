using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Data.SqlClient;
using SupplyGuard.Core;

namespace SupplyGuard.Api.Infrastructure;

public interface ICaseStore
{
    Task InitializeAsync(CancellationToken ct);
    Task<IReadOnlyList<SupplyCase>> ListAsync(CancellationToken ct);
    Task<SupplyCase?> GetAsync(string id, CancellationToken ct);
    Task<bool> InsertAsync(SupplyCase item, CancellationToken ct);
    Task<bool> ReplaceAsync(SupplyCase item, int expectedVersion, CancellationToken ct, WorkflowSignal? signal = null);
    Task<IReadOnlyList<WorkflowOutboxMessage>> PendingOutboxAsync(CancellationToken ct);
    Task MarkOutboxDeliveredAsync(string id, string? error, CancellationToken ct);
    Task<bool> IsReadyAsync(CancellationToken ct);
}

public sealed record WorkflowSignal(string Event, int Version, string InstanceId);
public sealed record WorkflowOutboxMessage(string Id, string CaseId, string Event, int Version, string InstanceId);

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
    public async Task<bool> InsertAsync(SupplyCase item, CancellationToken ct)
    {
        await _mutex.WaitAsync(ct);
        try
        {
            var cases = await ReadAsync(ct);
            if (cases.Any(c => c.Id == item.Id)) return false;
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
            if (index < 0 || cases[index].Version != expectedVersion || item.Version != expectedVersion + 1) return false;
            cases[index] = item;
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

public sealed class SqlCaseStore(IConfiguration config, ILogger<SqlCaseStore> logger) : ICaseStore
{
    private readonly string _connectionString = ValidateConnectionString(config.GetConnectionString("SupplyGuard"));
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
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
        await using var connection = new SqlConnection(_connectionString);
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
            """, connection);
        await command.ExecuteNonQueryAsync(ct);
        Volatile.Write(ref _schemaReady, 1);
    }
    public async Task<IReadOnlyList<SupplyCase>> ListAsync(CancellationToken ct)
    {
        await using var connection = new SqlConnection(_connectionString);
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
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(ct);
        await EnsureSchemaAsync(connection, ct);
        await using var command = new SqlCommand("SELECT Payload,RowVersion FROM dbo.SupplyCases WHERE Id=@id", connection);
        command.Parameters.AddWithValue("@id", id);
        await using var reader = await command.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct)
            ? JsonSerializer.Deserialize<SupplyCase>(reader.GetString(0), Json)! with { RowVersionToken = reader.GetFieldValue<byte[]>(1) }
            : null;
    }
    public async Task<bool> InsertAsync(SupplyCase item, CancellationToken ct)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(ct);
        await EnsureSchemaAsync(connection, ct);
        await using var command = new SqlCommand("INSERT dbo.SupplyCases(Id,Version,UpdatedAt,Payload) VALUES(@id,@version,@updated,@payload)", connection);
        AddParameters(command, item);
        try { await command.ExecuteNonQueryAsync(ct); return true; }
        catch (SqlException ex) when (ex.Number is 2601 or 2627) { return false; }
    }
    public async Task<bool> ReplaceAsync(SupplyCase item, int expectedVersion, CancellationToken ct, WorkflowSignal? signal = null)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(ct);
        await EnsureSchemaAsync(connection, ct);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(ct);
        await using var command = new SqlCommand(
            "UPDATE dbo.SupplyCases SET Version=@version,UpdatedAt=@updated,Payload=@payload WHERE Id=@id AND Version=@expected AND RowVersion=@rowVersion", connection, transaction);
        AddParameters(command, item);
        command.Parameters.AddWithValue("@expected", expectedVersion);
        if (item.RowVersionToken is null) { await transaction.RollbackAsync(ct); return false; }
        command.Parameters.Add("@rowVersion", System.Data.SqlDbType.Timestamp, 8).Value = item.RowVersionToken;
        var changed = await command.ExecuteNonQueryAsync(ct);
        if (changed == 1 && signal is not null)
        {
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
    public async Task<IReadOnlyList<WorkflowOutboxMessage>> PendingOutboxAsync(CancellationToken ct)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(ct);
        await EnsureSchemaAsync(connection, ct);
        await using var command = new SqlCommand(
            "SELECT TOP (20) Id,CaseId,Event,Version,InstanceId FROM dbo.SupplyGuardOutbox WITH (READPAST,UPDLOCK) WHERE DeliveredAt IS NULL ORDER BY CreatedAt", connection);
        await using var reader = await command.ExecuteReaderAsync(ct);
        var messages = new List<WorkflowOutboxMessage>();
        while (await reader.ReadAsync(ct))
            messages.Add(new WorkflowOutboxMessage(reader.GetGuid(0).ToString("N"), reader.GetString(1),
                reader.GetString(2), reader.GetInt32(3), reader.GetString(4)));
        return messages;
    }
    public async Task MarkOutboxDeliveredAsync(string id, string? error, CancellationToken ct)
    {
        await using var connection = new SqlConnection(_connectionString);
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
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(ct);
        await using var command = new SqlCommand("""
            SELECT CASE WHEN OBJECT_ID(N'dbo.SupplyCases', N'U') IS NOT NULL
              AND OBJECT_ID(N'dbo.SupplyGuardOutbox', N'U') IS NOT NULL THEN 1 ELSE 0 END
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
