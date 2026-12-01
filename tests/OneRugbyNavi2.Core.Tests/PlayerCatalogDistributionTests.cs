using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Xunit;

namespace OneRugbyNavi2.Core.Tests;

public sealed class PlayerCatalogDistributionTests
{
    [Fact]
    public async Task DownloadsValidatedV2GenerationAndReusesVerifiedShardForSameRevision()
    {
        var (manifest, shardPath, shardBytes) = Fixture();
        var handler = new FixtureHandler(manifest, shardPath, shardBytes);
        using var http = new HttpClient(handler);
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            var service = new PlayerCatalogDistributionService(http, directory);
            var first = await service.UpdateAsync();
            var second = await service.UpdateAsync();
            Assert.Single(first.Catalog.Players);
            Assert.Equal(7, first.Catalog.DistributionRevision);
            Assert.False(second.Changed);
            Assert.Equal(2, handler.ManifestRequests);
            Assert.Equal(1, handler.ShardRequests);
            Assert.Equal("A-2", second.Catalog.Players[0].RegistrationCategories[0].Category);
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true); }
    }

    [Fact]
    public async Task RejectsTamperedShardAndKeepsPreviouslyCommittedGeneration()
    {
        var (manifest, shardPath, shardBytes) = Fixture();
        var handler = new FixtureHandler(manifest, shardPath, shardBytes);
        using var http = new HttpClient(handler);
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            var service = new PlayerCatalogDistributionService(http, directory);
            await service.UpdateAsync();
            var (nextManifest, nextPath, nextShard) = Fixture(changed: true);
            handler.ReplaceGeneration(nextManifest, nextPath, nextShard);
            handler.Tamper = true;
            handler.Revision = 8;
            await Assert.ThrowsAsync<InvalidDataException>(() => service.UpdateAsync());
            var cached = await service.LoadCachedAsync();
            Assert.Equal(7, cached!.DistributionRevision);
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true); }
    }

    [Fact]
    public async Task AcceptsADeclaredFutureCategoryCodeAndDisplaysItSafely()
    {
        var (manifest, shardPath, shardBytes) = Fixture(category: "D-1");
        var handler = new FixtureHandler(manifest, shardPath, shardBytes);
        using var http = new HttpClient(handler);
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            var result = await new PlayerCatalogDistributionService(http, directory).UpdateAsync();
            Assert.Equal("D-1", result.Catalog.Players[0].RegistrationCategories[0].Category);
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true); }
    }

    [Fact]
    public async Task Concurrent_updates_for_one_cache_directory_share_the_same_request()
    {
        var (manifest, shardPath, shardBytes) = Fixture();
        var handler = new FixtureHandler(manifest, shardPath, shardBytes);
        using var http = new HttpClient(handler);
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            var service = new PlayerCatalogDistributionService(http, directory);
            var results = await Task.WhenAll(service.UpdateAsync(), service.UpdateAsync());
            Assert.All(results, result => Assert.Equal(7, result.Catalog.DistributionRevision));
            Assert.Equal(1, handler.ManifestRequests);
            Assert.Equal(1, handler.ShardRequests);
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true); }
    }

    [Fact]
    public async Task Corrupt_current_envelope_falls_back_to_previous_verified_generation()
    {
        var (manifest, shardPath, shardBytes) = Fixture();
        var handler = new FixtureHandler(manifest, shardPath, shardBytes);
        using var http = new HttpClient(handler);
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            var service = new PlayerCatalogDistributionService(http, directory);
            await service.UpdateAsync();
            var (nextManifest, nextPath, nextShard) = Fixture(changed: true);
            handler.ReplaceGeneration(nextManifest, nextPath, nextShard);
            handler.Revision = 8;
            await service.UpdateAsync();
            await File.WriteAllTextAsync(Path.Combine(directory, "player-data-v2-current.json"), "{}");

            var recovered = await service.LoadCachedAsync();
            Assert.Equal(7, recovered!.DistributionRevision);
            Assert.True(PlayerCatalogDistributionService.WasV2Installed(directory));
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true); }
    }

    [Fact]
    public async Task Regressed_remote_revision_is_rejected_after_current_generation_is_active()
    {
        var (manifest, shardPath, shardBytes) = Fixture();
        var handler = new FixtureHandler(manifest, shardPath, shardBytes);
        using var http = new HttpClient(handler);
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            var service = new PlayerCatalogDistributionService(http, directory);
            await service.UpdateAsync();
            var (nextManifest, nextPath, nextShard) = Fixture(changed: true);
            handler.ReplaceGeneration(nextManifest, nextPath, nextShard);
            handler.Revision = 8;
            await service.UpdateAsync();
            handler.Revision = 7;
            await Assert.ThrowsAsync<InvalidDataException>(() => service.UpdateAsync());
            Assert.Equal(8, (await service.LoadCachedAsync())!.DistributionRevision);
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true); }
    }

    private static (string Manifest, string Path, byte[] Shard) Fixture(bool changed = false, string category = "A-2")
    {
        const string season = "2026-27";
        var player = new
        {
            playerId = "fixture-1", leagueOnePlayerId = "1", currentTeamId = "100", currentTeamName = "Fixture RFC",
            division = "DIV1", lifecycleStatus = "active", externalIds = new Dictionary<string, string> { ["leagueone"] = "1" },
            nameJa = changed ? "変更されたテスト選手" : "テスト選手", aliases = Array.Empty<string>(), positions = new[] { "PR" },
            schools = Array.Empty<string>(), teamHistory = Array.Empty<object>(), representativeHistory = Array.Empty<object>(),
            sources = new[] { new { publisher = "Fixture", url = "https://example.test/p", checkedOn = "2026-01-01", fields = new[] { "nameJa" } } },
            registrationCategories = new[] { new { season = season, category, verificationStatus = "official", sources = new[] { new { publisher = "Fixture", url = "https://example.test/cat", checkedOn = "2026-01-01", fields = new[] { "registrationCategories" } } } } }
        };
        var shard = JsonSerializer.SerializeToUtf8Bytes(new { schemaVersion = 2, season, teamId = "100", players = new[] { player } });
        var hash = Convert.ToHexString(SHA256.HashData(shard)).ToLowerInvariant();
        var path = $"snapshots/{season}/teams/100/{hash}.json";
        var manifest = JsonSerializer.Serialize(new
        {
            formatVersion = 2, schemaVersion = 2, season, revision = 7, updatedAtUtc = "2026-12-01T00:00:00Z",
            teams = new[] { new { teamId = "100", name = "Fixture RFC", division = "DIV1" } },
            categoryDefinitions = new Dictionary<string, string[]> { [season] = new[] { "A-1", "A-2", "B", "C", category }.Distinct().ToArray() },
            shards = new[] { new { path, teamId = "100", sha256 = hash, byteLength = shard.Length, playerCount = 1 } },
            playerCount = 1, summary = new { activePlayerCount = 1, archivePlayerCount = 0 }
        });
        return (manifest, path, shard);
    }

    private sealed class FixtureHandler(string manifest, string path, byte[] shard) : HttpMessageHandler
    {
        private string _manifest = manifest;
        private string _path = path;
        private byte[] _shard = shard;
        public int ManifestRequests { get; private set; }
        public int ShardRequests { get; private set; }
        public bool Tamper { get; set; }
        public int Revision { get; set; } = 7;
        public void ReplaceGeneration(string newManifest, string newPath, byte[] newShard)
        { _manifest = newManifest; _path = newPath; _shard = newShard; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.RequestUri == PlayerCatalogDistributionService.DefaultManifestUri)
            {
                ManifestRequests++;
                var json = Revision == 7 ? _manifest : _manifest.Replace("\"revision\":7", "\"revision\":8", StringComparison.Ordinal);
                return RespondAsync(json, request, cancellationToken);
            }
            if (request.RequestUri!.AbsolutePath.EndsWith(_path, StringComparison.Ordinal))
            {
                ShardRequests++;
                var bytes = Tamper ? _shard.Concat(new byte[] { 0 }).ToArray() : _shard;
                return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new ByteArrayContent(bytes), RequestMessage = request });
            }
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.NotFound) { RequestMessage = request });
        }

        private static async Task<HttpResponseMessage> RespondAsync(string json, HttpRequestMessage request, CancellationToken cancellationToken)
        {
            await Task.Delay(50, cancellationToken);
            return new HttpResponseMessage(System.Net.HttpStatusCode.OK)
                { Content = new StringContent(json, Encoding.UTF8, "application/json"), RequestMessage = request };
        }
    }
}
