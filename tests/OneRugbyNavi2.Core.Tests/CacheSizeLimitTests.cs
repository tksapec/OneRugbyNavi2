using System.Net;
using Xunit;

namespace OneRugbyNavi2.Core.Tests;

public sealed class CacheSizeLimitTests
{
    [Fact]
    public async Task Oversized_legacy_player_cache_is_ignored()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
        try
        {
            var validCatalog = await File.ReadAllTextAsync(Path.Combine("Fixtures", "league-one-players-2026-27.json"));
            var oversizedCatalog = validCatalog + new string(' ', checked((int)(32L * 1024 * 1024 + 1 - validCatalog.Length)));
            await File.WriteAllTextAsync(path, oversizedCatalog);

            Assert.Null(await PlayerCatalogCache.TryLoadAsync(path));
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }

    [Fact]
    public async Task Oversized_team_catalog_cache_is_ignored_and_falls_back()
    {
        var cacheRoot = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(cacheRoot);
        var cachePath = Path.Combine(cacheRoot, "team-index-2027.json");
        try
        {
            await using (var file = new FileStream(cachePath, FileMode.CreateNew, FileAccess.Write))
                file.SetLength(4L * 1024 * 1024 + 1);

            Assert.False(TeamCatalogFetcher.IsCacheFileWithinSizeLimit(cachePath));
            using var client = new HttpClient(new OfflineHandler());
            var result = await new TeamCatalogFetcher(client, cacheRoot).GetAsync(2027);

            Assert.True(result.UsedFallback);
            Assert.NotEqual(SyncReadiness.Ready, result.Snapshot.Readiness);
        }
        finally { Directory.Delete(cacheRoot, recursive: true); }
    }

    private sealed class OfflineHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => throw new HttpRequestException("synthetic offline response");
    }
}
