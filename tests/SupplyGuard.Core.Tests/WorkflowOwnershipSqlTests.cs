using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using SupplyGuard.Api.Infrastructure;
using SupplyGuard.Core;
using System.Security.Claims;
using Xunit;

namespace SupplyGuard.Core.Tests;

public sealed class WorkflowOwnershipSqlTests
{
    [SqlServerFact]
    public async Task StartingWorkflowCommitsOwnerAndOutboxWithCaseOrRollsEverythingBack()
    {
        var connectionString = Environment.GetEnvironmentVariable("SUPPLYGUARD_TEST_SQL_CONNECTION")!;
        var settings = new SqlConnectionStringBuilder(connectionString);
        if (!settings.DataSource.StartsWith("127.0.0.1,", StringComparison.Ordinal))
            throw new InvalidOperationException("SQL integration tests require a loopback-only server.");
        settings.InitialCatalog = "master";
        var database = $"supplyguard_test_{Guid.NewGuid():N}";
        await using (var admin = new SqlConnection(settings.ConnectionString))
        {
            await admin.OpenAsync();
            await using var create = new SqlCommand($"CREATE DATABASE [{database}]", admin);
            await create.ExecuteNonQueryAsync();
        }

        settings.InitialCatalog = database;
        var databaseConnectionString = settings.ConnectionString;
        var store = new SqlCaseStore(new ConfigurationBuilder().Build(), NullLogger<SqlCaseStore>.Instance,
            () => new SqlConnection(databaseConnectionString));
        await store.InitializeAsync(CancellationToken.None);
        await using (var setup = new SqlConnection(databaseConnectionString))
        {
            await setup.OpenAsync();
            await using var drop = new SqlCommand("DROP TABLE dbo.SupplyGuardWorkflowInstances", setup);
            await drop.ExecuteNonQueryAsync();
        }
        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ =>
            new SqlCaseStore(new ConfigurationBuilder().Build(), NullLogger<SqlCaseStore>.Instance,
                () => new SqlConnection(databaseConnectionString)).InitializeAsync(CancellationToken.None)));

        var item = NewCase("case-a");
        Assert.True(await store.InsertAsync(item, CancellationToken.None));
        var loaded = (await store.GetAsync(item.Id, CancellationToken.None))!;
        var next = loaded with { Version = 2, Status = "investigating" };
        var start = new WorkflowSignal("start", 2, "case-a-2");
        Assert.True(await store.ReplaceAsync(next, 1, CancellationToken.None, start));

        await using var connection = new SqlConnection(databaseConnectionString);
        await connection.OpenAsync();
        await using (var owner = new SqlCommand("""
            SELECT CaseId,StartVersion,Backend FROM dbo.SupplyGuardWorkflowInstances WHERE InstanceId=N'case-a-2'
            """, connection))
        await using (var reader = await owner.ExecuteReaderAsync())
        {
            Assert.True(await reader.ReadAsync());
            Assert.Equal("case-a", reader.GetString(0));
            Assert.Equal(2, reader.GetInt32(1));
            Assert.Equal("legacy", reader.GetString(2));
            Assert.False(await reader.ReadAsync());
        }
        var message = Assert.Single(await store.PendingOutboxAsync(CancellationToken.None));
        Assert.Equal("case-a-2", message.InstanceId);
        Assert.Equal("case-a", message.OwnerCaseId);
        Assert.Equal("legacy", message.Backend);
        Assert.Equal(2, message.OwnerStartVersion);
        OutboxDispatcher.EnsureBackendRoute(message);
        Assert.Equal(new WorkflowInstanceOwner("case-a-2", "case-a", 2, "legacy"),
            await store.GetWorkflowOwnerAsync("case-a-2", CancellationToken.None));
        Assert.Null(await store.GetWorkflowOwnerAsync("unmapped", CancellationToken.None));
        Assert.Equal(2, (await store.GetAsync(item.Id, CancellationToken.None))!.Version);

        Assert.False(await store.ReplaceAsync(next, 1, CancellationToken.None, start));
        Assert.Single(await store.PendingOutboxAsync(CancellationToken.None));

        var conflicting = NewCase("case-b");
        Assert.True(await store.InsertAsync(conflicting, CancellationToken.None));
        await using (var reserve = new SqlCommand("""
            INSERT dbo.SupplyGuardWorkflowInstances(InstanceId,CaseId,StartVersion,Backend,CreatedAt)
            VALUES(N'case-b-2',N'case-b',2,N'legacy',SYSUTCDATETIME())
            """, connection))
            await reserve.ExecuteNonQueryAsync();
        var before = (await store.GetAsync(conflicting.Id, CancellationToken.None))!;
        await Assert.ThrowsAsync<SqlException>(() => store.ReplaceAsync(
            before with { Version = 2, Status = "investigating" }, 1, CancellationToken.None,
            new WorkflowSignal("start", 2, "case-b-2")));
        Assert.Equal(1, (await store.GetAsync(conflicting.Id, CancellationToken.None))!.Version);
        Assert.Single(await store.PendingOutboxAsync(CancellationToken.None));

        await Assert.ThrowsAsync<InvalidOperationException>(() => store.ReplaceAsync(
            before with { Version = 2, Status = "investigating" }, 1, CancellationToken.None,
            new WorkflowSignal("start", 2, "wrong-instance")));
        Assert.Equal(1, (await store.GetAsync(conflicting.Id, CancellationToken.None))!.Version);

        var outboxFailure = NewCase("case-c");
        Assert.True(await store.InsertAsync(outboxFailure, CancellationToken.None));
        await using (var blockStart = new SqlCommand("""
            ALTER TABLE dbo.SupplyGuardOutbox WITH NOCHECK
            ADD CONSTRAINT CK_Test_BlockStart CHECK (Event <> N'start')
            """, connection))
            await blockStart.ExecuteNonQueryAsync();
        var beforeOutboxFailure = (await store.GetAsync(outboxFailure.Id, CancellationToken.None))!;
        await Assert.ThrowsAsync<SqlException>(() => store.ReplaceAsync(
            beforeOutboxFailure with { Version = 2, Status = "investigating" }, 1, CancellationToken.None,
            new WorkflowSignal("start", 2, "case-c-2")));
        Assert.Equal(1, (await store.GetAsync(outboxFailure.Id, CancellationToken.None))!.Version);
        Assert.Null(await store.GetWorkflowOwnerAsync("case-c-2", CancellationToken.None));
        Assert.Single(await store.PendingOutboxAsync(CancellationToken.None));
        await using (var unblockStart = new SqlCommand(
            "ALTER TABLE dbo.SupplyGuardOutbox DROP CONSTRAINT CK_Test_BlockStart", connection))
            await unblockStart.ExecuteNonQueryAsync();

        var decisionCase = NewCase("case-d") with
        {
            Version = 3, Status = "awaitingApproval",
            Proposal = new ProposalInfo(3, "hash", DateTimeOffset.UtcNow.AddHours(1), "proposal")
        };
        Assert.True(await store.InsertAsync(decisionCase, CancellationToken.None));
        await using (var reserveSchedulerOwner = new SqlCommand("""
            INSERT dbo.SupplyGuardWorkflowInstances(InstanceId,CaseId,StartVersion,Backend,CreatedAt)
            VALUES(N'case-d-2',N'case-d',2,N'scheduler',SYSUTCDATETIME())
            """, connection))
            await reserveSchedulerOwner.ExecuteNonQueryAsync();
        var beforeDecision = (await store.GetAsync(decisionCase.Id, CancellationToken.None))!;
        var approved = beforeDecision with { Version = 4, Status = "approved" };
        var decisionSignal = new WorkflowSignal("approve", 4, "case-d-2");
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            store.ReplaceAsync(approved, 3, CancellationToken.None, decisionSignal));
        Assert.Equal("awaitingApproval", (await store.GetAsync(decisionCase.Id, CancellationToken.None))!.Status);
        Assert.Single(await store.PendingOutboxAsync(CancellationToken.None));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            store.ReplaceAsync(approved, 3, CancellationToken.None, decisionSignal with { InstanceId = "case-d-1" }));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            store.ReplaceAsync(approved, 3, CancellationToken.None, decisionSignal with { Version = 3 }));
        await using (var wrongCaseOwner = new SqlCommand("""
            UPDATE dbo.SupplyGuardWorkflowInstances SET Backend=N'legacy',CaseId=N'case-other'
            WHERE InstanceId=N'case-d-2'
            """, connection))
            await wrongCaseOwner.ExecuteNonQueryAsync();
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            store.ReplaceAsync(approved, 3, CancellationToken.None, decisionSignal));
        Assert.Equal("awaitingApproval", (await store.GetAsync(decisionCase.Id, CancellationToken.None))!.Status);
        await using (var restoreLegacyOwner = new SqlCommand("""
            UPDATE dbo.SupplyGuardWorkflowInstances SET CaseId=N'case-d' WHERE InstanceId=N'case-d-2'
            """, connection))
            await restoreLegacyOwner.ExecuteNonQueryAsync();
        Assert.True(await store.ReplaceAsync(approved, 3, CancellationToken.None, decisionSignal));
        Assert.Equal("approved", (await store.GetAsync(decisionCase.Id, CancellationToken.None))!.Status);
        Assert.Equal(2, (await store.PendingOutboxAsync(CancellationToken.None)).Count);

        var historicalCase = NewCase("case-e") with
        {
            Version = 3, Status = "awaitingApproval",
            Proposal = new ProposalInfo(3, "hash", DateTimeOffset.UtcNow.AddHours(1), "proposal")
        };
        Assert.True(await store.InsertAsync(historicalCase, CancellationToken.None));
        var historical = (await store.GetAsync(historicalCase.Id, CancellationToken.None))!;
        Assert.True(await store.ReplaceAsync(historical with { Version = 4, Status = "rejected" }, 3,
            CancellationToken.None, new WorkflowSignal("reject", 4, "case-e-2")));
        Assert.Equal(3, (await store.PendingOutboxAsync(CancellationToken.None)).Count);

        var schedulerCase = NewCase("case-f");
        Assert.True(await store.InsertAsync(schedulerCase, CancellationToken.None));
        var schedulerStart = new WorkflowSignal("start", 2, "case-f-2", "scheduler");
        await Assert.ThrowsAsync<InvalidOperationException>(() => store.ReplaceAsync(
            schedulerCase with { Version = 2, Status = "investigating" }, 1, CancellationToken.None, schedulerStart));
        var schedulerStore = new SqlCaseStore(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["Workflow:SchedulerEnabled"] = "true",
                ["Workflow:SchedulerOwnershipReconciled"] = "true"
            }).Build(),
            NullLogger<SqlCaseStore>.Instance, () => new SqlConnection(databaseConnectionString));
        var storedSchedulerCase = (await schedulerStore.GetAsync(schedulerCase.Id, CancellationToken.None))!;
        Assert.True(await schedulerStore.ReplaceAsync(storedSchedulerCase with { Version = 2, Status = "investigating" }, 1,
            CancellationToken.None, schedulerStart));
        Assert.Equal("scheduler", (await schedulerStore.GetWorkflowOwnerAsync("case-f-2", CancellationToken.None))!.Backend);
        var schedulerApproval = (await schedulerStore.GetAsync(schedulerCase.Id, CancellationToken.None))! with
        {
            Version = 3, Status = "awaitingApproval",
            Proposal = new ProposalInfo(3, "scheduler-hash", DateTimeOffset.UtcNow.AddHours(1), "proposal")
        };
        Assert.True(await schedulerStore.ReplaceAsync(schedulerApproval, 2, CancellationToken.None));
        var storedApproval = (await schedulerStore.GetAsync(schedulerCase.Id, CancellationToken.None))!;
        Assert.True(await schedulerStore.ReplaceAsync(storedApproval with { Version = 4, Status = "approved" }, 3,
            CancellationToken.None, new WorkflowSignal("approve", 4, "case-f-2", "scheduler")));
        Assert.Contains(await schedulerStore.PendingOutboxAsync(CancellationToken.None),
            message => message.CaseId == "case-f" && message.Backend == "scheduler" && message.Event == "approve");

        var unmappedDecision = NewCase("case-g") with
        {
            Version = 3, Status = "awaitingApproval",
            Proposal = new ProposalInfo(3, "unmapped-hash", DateTimeOffset.UtcNow.AddHours(1), "proposal")
        };
        Assert.True(await schedulerStore.InsertAsync(unmappedDecision, CancellationToken.None));
        var storedUnmappedDecision = (await schedulerStore.GetAsync(unmappedDecision.Id, CancellationToken.None))!;
        await Assert.ThrowsAsync<InvalidOperationException>(() => schedulerStore.ReplaceAsync(
            storedUnmappedDecision with { Version = 4, Status = "approved" }, 3, CancellationToken.None,
            new WorkflowSignal("approve", 4, "case-g-2", "legacy")));
        Assert.Equal("awaitingApproval", (await schedulerStore.GetAsync(unmappedDecision.Id, CancellationToken.None))!.Status);

        var candidates = Enumerable.Range(0, 6).Select(i =>
            NewCase($"concurrent-{i}") with { Product = NewCase("concurrent-product").Product }).ToArray();
        var inserts = await Task.WhenAll(candidates.Select(candidate => store.InsertAsync(candidate, CancellationToken.None)));
        Assert.Single(inserts, inserted => inserted);
        var retained = candidates[Array.FindIndex(inserts, inserted => inserted)];
        var duplicate = NewCase("legacy-duplicate") with { Product = retained.Product };
        await using (var seed = new SqlCommand("""
            INSERT dbo.SupplyCases(Id,Version,UpdatedAt,Payload) VALUES(@id,@version,@updated,@payload)
            """, connection))
        {
            seed.Parameters.AddWithValue("@id", duplicate.Id);
            seed.Parameters.AddWithValue("@version", duplicate.Version);
            seed.Parameters.AddWithValue("@updated", duplicate.UpdatedAt.UtcDateTime);
            seed.Parameters.AddWithValue("@payload", System.Text.Json.JsonSerializer.Serialize(duplicate,
                new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web)));
            await seed.ExecuteNonQueryAsync();
        }
        Assert.False(await store.SupersedeAsync(duplicate.Id, duplicate.Version, retained.Id, retained.Version + 1,
            "reviewer", CancellationToken.None));
        Assert.True(await store.SupersedeAsync(duplicate.Id, duplicate.Version, retained.Id, retained.Version,
            "reviewer", CancellationToken.None));
        var superseded = (await store.GetAsync(duplicate.Id, CancellationToken.None))!;
        Assert.Equal("superseded", superseded.Status);
        Assert.Equal(duplicate.Evidence, superseded.Evidence);
        Assert.Contains(retained.Id, superseded.Activity[^1].Message);
        Assert.False(await store.ReplaceAsync(superseded with { Version = superseded.Version + 1, Status = "open" },
            superseded.Version, CancellationToken.None));
    }

    [Fact]
    public void ProductionConstructorRejectsSqlPasswordAuthentication()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:SupplyGuard"] = "Server=127.0.0.1;Database=unused;User ID=unused;Password=unused;Encrypt=True"
        }).Build();
        Assert.Throws<InvalidOperationException>(() => new SqlCaseStore(config, NullLogger<SqlCaseStore>.Instance));
    }

    [Fact]
    public void DispatcherRejectsMismatchedOrNonLegacyOwnership()
    {
        var old = new WorkflowOutboxMessage("id", "case-a", "start", 2, "case-a-2");
        OutboxDispatcher.EnsureBackendRoute(old);
        Assert.Throws<InvalidOperationException>(() => OutboxDispatcher.EnsureBackendRoute(old, allowUnmappedLegacy: false));
        OutboxDispatcher.EnsureBackendRoute(old with { OwnerCaseId = "case-a", Backend = "legacy", OwnerStartVersion = 2 });
        Assert.Throws<InvalidOperationException>(() =>
            OutboxDispatcher.EnsureBackendRoute(old with { OwnerCaseId = "case-b", Backend = "legacy", OwnerStartVersion = 2 }));
        Assert.Throws<InvalidOperationException>(() =>
            OutboxDispatcher.EnsureBackendRoute(old with { OwnerCaseId = "case-a", Backend = "unknown", OwnerStartVersion = 2 }));
        Assert.Throws<InvalidOperationException>(() =>
            OutboxDispatcher.EnsureBackendRoute(old with { OwnerCaseId = "case-a" }));
        Assert.Throws<InvalidOperationException>(() =>
            OutboxDispatcher.EnsureBackendRoute(old with { OwnerCaseId = "case-a", Backend = "legacy", OwnerStartVersion = 3 }));
        Assert.Throws<InvalidOperationException>(() =>
            OutboxDispatcher.EnsureBackendRoute(old with { OwnerCaseId = "case-a", Backend = "legacy", OwnerStartVersion = 2, Version = 3 }));
        OutboxDispatcher.EnsureBackendRoute(old with
            { Event = "approve", Version = 4, OwnerCaseId = "case-a", Backend = "legacy", OwnerStartVersion = 2 });
        OutboxDispatcher.EnsureBackendRoute(old with
            { OwnerCaseId = "case-a", Backend = "scheduler", OwnerStartVersion = 2 });
    }

    [Fact]
    public void BackendRoutingRequiresExplicitSchedulerEnablementAndBindsCallerIdentity()
    {
        Assert.Equal("legacy", WorkflowBackendRouting.SelectNewBackend(new ConfigurationBuilder().Build()));
        var values = new Dictionary<string, string?>
        {
            ["Authentication:TenantId"] = "tenant",
            ["Workflow:StartBackend"] = "scheduler",
            ["Workflow:SchedulerEnabled"] = "true",
            ["Workflow:SchedulerOwnershipReconciled"] = "true",
            ["Workflow:SchedulerFunctionIdentityObjectId"] = "11111111-1111-1111-1111-111111111111",
            ["Workflow:FunctionIdentityObjectId"] = "22222222-2222-2222-2222-222222222222",
            ["Workflow:SchedulerFunctionUrl"] = "https://scheduler.example.test/api/workflows",
            ["Workflow:SchedulerFunctionAudience"] = "api://scheduler",
            ["Workflow:FunctionUrl"] = "https://legacy.example.test/api/workflows",
            ["Workflow:FunctionAudience"] = "api://legacy"
        };
        var config = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        Assert.Equal("scheduler", WorkflowBackendRouting.SelectNewBackend(config));
        Assert.Equal(("https://scheduler.example.test/api/workflows", "api://scheduler"),
            WorkflowBackendRouting.GetEndpoint(config, "scheduler"));
        Assert.Equal(("https://legacy.example.test/api/workflows", "api://legacy"),
            WorkflowBackendRouting.GetEndpoint(config, "legacy"));

        ClaimsPrincipal Principal(string oid, string tid = "tenant") => new(new ClaimsIdentity(
            [new Claim("oid", oid), new Claim("tid", tid)], "test"));
        Assert.Equal("scheduler", WorkflowBackendRouting.GetFunctionBackend(Principal("11111111-1111-1111-1111-111111111111"), config));
        Assert.Equal("legacy", WorkflowBackendRouting.GetFunctionBackend(Principal("22222222-2222-2222-2222-222222222222"), config));
        Assert.Null(WorkflowBackendRouting.GetFunctionBackend(Principal("11111111-1111-1111-1111-111111111111", "other"), config));
        Assert.Null(WorkflowBackendRouting.GetFunctionBackend(Principal("other-oid"), config));

        values["Workflow:SchedulerEnabled"] = "false";
        var disabled = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        Assert.Throws<InvalidOperationException>(() => WorkflowBackendRouting.SelectNewBackend(disabled));
        Assert.Throws<InvalidOperationException>(() => WorkflowBackendRouting.GetEndpoint(disabled, "scheduler"));
        Assert.Null(WorkflowBackendRouting.GetFunctionBackend(
            Principal("11111111-1111-1111-1111-111111111111"), disabled));
        values["Workflow:SchedulerEnabled"] = "true";
        values["Workflow:SchedulerOwnershipReconciled"] = "false";
        var unreconciled = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        Assert.Throws<InvalidOperationException>(() => WorkflowBackendRouting.SelectNewBackend(unreconciled));
        Assert.Throws<InvalidOperationException>(() => WorkflowBackendRouting.GetEndpoint(unreconciled, "scheduler"));
        Assert.Null(WorkflowBackendRouting.GetFunctionBackend(
            Principal("11111111-1111-1111-1111-111111111111"), unreconciled));
        values["Workflow:SchedulerOwnershipReconciled"] = "true";
        values["Workflow:SchedulerFunctionIdentityObjectId"] = null;
        var noIdentity = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        Assert.Throws<InvalidOperationException>(() => WorkflowBackendRouting.SelectNewBackend(noIdentity));
    }

    [Fact]
    public void LegacyCallbackMustMatchARecordedOwnerWhenPresent()
    {
        var owner = new WorkflowInstanceOwner("case-a-2", "case-a", 2, "legacy");
        Assert.True(WorkflowOwnership.IsLegacyOwner(null, "case-a", 2));
        Assert.True(WorkflowOwnership.IsLegacyOwner(owner, "case-a", 2));
        Assert.True(WorkflowOwnership.IsBackendOwner(owner with { Backend = "scheduler" }, "case-a", 2, "scheduler"));
        Assert.False(WorkflowOwnership.IsLegacyOwner(owner with { Backend = "scheduler" }, "case-a", 2));
        Assert.False(WorkflowOwnership.IsLegacyOwner(owner with { CaseId = "case-b" }, "case-a", 2));
        Assert.False(WorkflowOwnership.IsLegacyOwner(owner with { StartVersion = 3 }, "case-a", 2));
        Assert.False(WorkflowOwnership.IsLegacyOwner(owner with { InstanceId = "case-a-1" }, "case-a", 2));
        Assert.False(WorkflowOwnership.IsBackendOwner(owner, "case-a", 2, "scheduler"));
        Assert.False(WorkflowOwnership.IsBackendOwner(null, "case-a", 2, "scheduler", allowUnmappedLegacy: true));
        Assert.False(WorkflowOwnership.IsBackendOwner(null, "case-a", 2, "legacy", allowUnmappedLegacy: false));
    }

    private static SupplyCase NewCase(string id)
    {
        var now = DateTimeOffset.UtcNow;
        var source = SyntheticSourceGenerator.Create("normal-shortage", now);
        return new SupplyCase(id, id, source.Product with { Code = id }, source.Scenario, "open", 1, now, now,
            source.Stock, [], null, null, [], [], null, null, null, null, source.Evidence, [],
            new MetricsInfo(0, 0, 0, 0, 0), null);
    }

    private sealed class SqlServerFactAttribute : FactAttribute
    {
        public SqlServerFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("SUPPLYGUARD_TEST_SQL_CONNECTION")))
                Skip = "Requires a disposable loopback-only SQL Server test container.";
        }
    }
}
