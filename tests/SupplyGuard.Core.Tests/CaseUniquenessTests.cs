using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using SupplyGuard.Api.Infrastructure;
using SupplyGuard.Core;
using Xunit;

namespace SupplyGuard.Core.Tests;

public sealed class CaseUniquenessTests
{
    [Fact]
    public async Task ConcurrentCreationAllowsOneCurrentCasePerMedicine()
    {
        var path = Path.Combine(Path.GetTempPath(), $"supplyguard-{Guid.NewGuid():N}.json");
        try
        {
            var store = CreateStore(path);
            var items = Enumerable.Range(0, 8).Select(i => NewCase($"case-{i}")).ToArray();
            var inserted = await Task.WhenAll(items.Select(item => store.InsertAsync(item, CancellationToken.None)));
            Assert.Single(inserted, success => success);
            Assert.Single(await store.ListAsync(CancellationToken.None));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public async Task SupersedingPreservesHistoryAndChecksBothVersions()
    {
        var path = Path.Combine(Path.GetTempPath(), $"supplyguard-{Guid.NewGuid():N}.json");
        try
        {
            var retained = NewCase("retained") with { Status = "aiHandled" };
            var duplicate = NewCase("duplicate");
            await File.WriteAllTextAsync(path, JsonSerializer.Serialize(new[] { duplicate, retained },
                new JsonSerializerOptions(JsonSerializerDefaults.Web)));
            var store = CreateStore(path);
            Assert.False(await store.SupersedeAsync(duplicate.Id, duplicate.Version, retained.Id, retained.Version + 1, "reviewer", CancellationToken.None));
            Assert.True(await store.SupersedeAsync(duplicate.Id, duplicate.Version, retained.Id, retained.Version, "reviewer", CancellationToken.None));
            var saved = (await store.GetAsync(duplicate.Id, CancellationToken.None))!;
            Assert.Equal("superseded", saved.Status);
            Assert.Equal(duplicate.Evidence, saved.Evidence);
            Assert.Contains(retained.Id, saved.Activity[^1].Message);
            Assert.False(await store.InsertAsync(NewCase("third"), CancellationToken.None));
            Assert.False(await store.ReplaceAsync(saved with { Status = "open", Version = saved.Version + 1 }, saved.Version, CancellationToken.None));
        }
        finally { File.Delete(path); }
    }

    private static ReplayFileCaseStore CreateStore(string path) => new(
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Replay:DataPath"] = path }).Build(),
        new TestEnvironment());

    private static SupplyCase NewCase(string id)
    {
        var now = DateTimeOffset.UtcNow;
        var source = SyntheticSourceGenerator.Create("normal-shortage", now);
        return new SupplyCase(id, id, source.Product, source.Scenario, "open", 1, now, now,
            source.Stock, [], null, null, [], [], null, null, null, null, source.Evidence, [],
            new MetricsInfo(0, 0, 0, 0, 0), null);
    }

    private sealed class TestEnvironment : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "SupplyGuard";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = Path.GetTempPath();
        public string EnvironmentName { get; set; } = "Development";
        public string ContentRootPath { get; set; } = Path.GetTempPath();
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
