using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;

namespace OneRugbyNavi2.Core.Tests;

public sealed class PlayerCatalogDistributionTests
{
    [Fact]
    public void Serialized_envelope_size_uses_final_utf8_byte_count_and_accepts_exact_limit()
    {
        const int maximum = 32 * 1024 * 1024;
        var multibyteAndEscapedJson = JsonSerializer.SerializeToUtf8Bytes(new { value = "日本語\n\\\"" });
        Assert.True(Encoding.UTF8.GetByteCount("日本語") > "日本語".Length);
        Assert.True(multibyteAndEscapedJson.Length > Encoding.UTF8.GetByteCount("日本語\n\\\""));
        PlayerCatalogDistributionService.ValidateSerializedEnvelopeSize(maximum);
        PlayerCatalogDistributionService.ValidateSerializedEnvelopeSize(multibyteAndEscapedJson.Length);
        Assert.Throws<InvalidDataException>(() => PlayerCatalogDistributionService.ValidateSerializedEnvelopeSize(maximum + 1));
    }

    [Fact]
    public async Task Oversized_envelope_activation_preserves_current_previous_marker_and_allows_retry()
    {
        var (manifest, shardPath, shardBytes) = Fixture();
        var handler = new FixtureHandler(manifest, shardPath, shardBytes);
        using var http = new HttpClient(handler);
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            var service = new PlayerCatalogDistributionService(http, directory);
            await service.UpdateAsync();
            handler.Revision = 8;
            await service.UpdateAsync();
            var currentPath = Path.Combine(directory, "player-data-v2-current.json");
            var previousPath = Path.Combine(directory, "player-data-v2-previous.json");
            var markerPath = Path.Combine(directory, "player-data-v2-installed");
            var currentBefore = await File.ReadAllBytesAsync(currentPath);
            var previousBefore = await File.ReadAllBytesAsync(previousPath);
            var markerBefore = await File.ReadAllBytesAsync(markerPath);
            var oversized = new byte[32 * 1024 * 1024 + 1];

            await Assert.ThrowsAsync<InvalidDataException>(() => service.ActivateEnvelopeAsync(oversized, CancellationToken.None));

            Assert.Equal(currentBefore, await File.ReadAllBytesAsync(currentPath));
            Assert.Equal(previousBefore, await File.ReadAllBytesAsync(previousPath));
            Assert.Equal(markerBefore, await File.ReadAllBytesAsync(markerPath));
            Assert.Equal(8, (await service.LoadCachedAsync())!.DistributionRevision);

            var previousProbe = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(previousProbe);
                await File.WriteAllBytesAsync(Path.Combine(previousProbe, "player-data-v2-current.json"), previousBefore);
                Assert.Equal(7, (await PlayerCatalogDistributionService.LoadCachedCatalogAsync(previousProbe))!.DistributionRevision);
            }
            finally { if (Directory.Exists(previousProbe)) Directory.Delete(previousProbe, recursive: true); }

            handler.Revision = 9;
            Assert.Equal(9, (await service.UpdateAsync()).Catalog.DistributionRevision);
            Assert.Equal(9, (await service.LoadCachedAsync())!.DistributionRevision);
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true); }
    }

    [CandidatePlayerDataFact]
    public async Task Candidate_player_data_passes_the_production_distribution_validator()
    {
        var manifestPath = Path.GetFullPath(Environment.GetEnvironmentVariable(CandidatePlayerDataFactAttribute.ManifestEnvironmentVariable)!);
        Assert.Equal("manifest.json", Path.GetFileName(manifestPath));
        var releaseRoot = Path.GetDirectoryName(manifestPath)!;
        var cacheDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        using var http = new HttpClient(new CandidateReleaseHandler(releaseRoot));
        try
        {
            var result = await new PlayerCatalogDistributionService(http, cacheDirectory).UpdateAsync();
            Assert.Equal(11, result.Catalog.DistributionRevision);
            Assert.Equal("2026-27", result.Catalog.Season);
            Assert.Equal(1451, result.Catalog.Players.Count);
            Assert.Equal(27, result.Catalog.Players.Select(player => player.CurrentTeamId).Distinct(StringComparer.Ordinal).Count());
            var teams = await new TeamCatalogFetcher(http, cacheDirectory).GetAsync(2026, result.Catalog);
            Assert.Equal(SyncReadiness.Ready, teams.Snapshot.Readiness);
            Assert.Equal(27, teams.Snapshot.Teams.Count);
            Assert.Equal("選手データ配信（確認済み）", teams.SourceLabel);
            var cachedCatalog = await PlayerCatalogDistributionService.LoadCachedCatalogAsync(cacheDirectory);
            var cachedTeams = await new TeamCatalogFetcher(http, cacheDirectory).GetAsync(2026, cachedCatalog);
            Assert.Equal(SyncReadiness.Ready, cachedTeams.Snapshot.Readiness);
            Assert.Equal(27, cachedTeams.Snapshot.Teams.Count);
            Assert.DoesNotContain(result.Catalog.Players.SelectMany(player => player.RegistrationCategories),
                category => category.Season == "2026-27" && category.VerificationStatus == "conflict");
        }
        finally { if (Directory.Exists(cacheDirectory)) Directory.Delete(cacheDirectory, recursive: true); }
    }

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
            Assert.Equal(0, service.ShardCacheBudgetScans);
            Assert.Equal(0, service.ShardCacheBudgetEnvelopeReads);
            var second = await service.UpdateAsync();
            Assert.Single(first.Catalog.Players);
            Assert.Equal(7, first.Catalog.DistributionRevision);
            Assert.False(second.Changed);
            Assert.Equal(2, handler.ManifestRequests);
            Assert.Equal(1, handler.ShardRequests);
            Assert.Equal("A-2", second.Catalog.Players[0].RegistrationCategories[0].Category);
            var (nextManifest, nextPath, nextShard) = Fixture(changed: true);
            handler.ReplaceGeneration(nextManifest, nextPath, nextShard);
            handler.Revision = 8;
            var updated = await service.UpdateAsync();
            Assert.Equal(8, updated.Catalog.DistributionRevision);
            Assert.Equal(1, service.ShardCacheBudgetScans);
            Assert.Equal(1, service.ShardCacheBudgetEnvelopeReads);
            var (thirdManifest, thirdPath, thirdShard) = Fixture(changed: true, category: "B");
            handler.ReplaceGeneration(thirdManifest, thirdPath, thirdShard);
            handler.Revision = 9;
            var third = await service.UpdateAsync();
            Assert.Equal(9, third.Catalog.DistributionRevision);
            Assert.Equal(2, service.ShardCacheBudgetScans);
            Assert.Equal(3, service.ShardCacheBudgetEnvelopeReads);
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true); }
    }

    [Fact]
    public async Task Failed_shard_cache_eviction_preserves_active_generation_and_retry_recovers()
    {
        var (manifest, shardPath, shardBytes) = Fixture();
        var handler = new FixtureHandler(manifest, shardPath, shardBytes);
        using var http = new HttpClient(handler);
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var undeletablePath = Path.Combine(directory, "shards", "unreferenced.json");
        var failDelete = true;
        try
        {
            var service = new PlayerCatalogDistributionService(http, directory, path =>
            {
                if (failDelete && string.Equals(path, undeletablePath, StringComparison.Ordinal))
                    throw new IOException("Simulated filesystem delete failure.");
                File.Delete(path);
            });
            await service.UpdateAsync();

            await File.WriteAllBytesAsync(undeletablePath, new byte[32 * 1024 * 1024 + 1]);
            File.SetLastWriteTimeUtc(undeletablePath, DateTime.UtcNow.AddDays(-1));
            var (nextManifest, nextPath, nextShard) = Fixture(changed: true);
            handler.ReplaceGeneration(nextManifest, nextPath, nextShard);
            handler.Revision = 8;

            await Assert.ThrowsAsync<IOException>(() => service.UpdateAsync());

            Assert.True(File.Exists(undeletablePath));
            Assert.Equal(7, (await service.LoadCachedAsync())!.DistributionRevision);

            failDelete = false;
            var retry = await service.UpdateAsync();

            Assert.Equal(8, retry.Catalog.DistributionRevision);
            Assert.False(File.Exists(undeletablePath));
            Assert.Equal(8, (await service.LoadCachedAsync())!.DistributionRevision);
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true); }
    }

    [Fact]
    public async Task Protected_generations_that_fill_cache_budget_allow_validated_update_without_persisting_new_shard()
    {
        var (manifest, shardPath, shardBytes) = Fixture();
        var handler = new FixtureHandler(manifest, shardPath, shardBytes);
        using var http = new HttpClient(handler);
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            await new PlayerCatalogDistributionService(http, directory).UpdateAsync();
            var (secondManifest, secondPath, secondShard) = Fixture(changed: true);
            handler.ReplaceGeneration(secondManifest, secondPath, secondShard);
            handler.Revision = 8;
            await new PlayerCatalogDistributionService(http, directory).UpdateAsync();
            var (thirdManifest, thirdPath, thirdShard) = Fixture(changed: true, category: "B");
            handler.ReplaceGeneration(thirdManifest, thirdPath, thirdShard);
            handler.Revision = 9;
            var protectedAndIncomingBytes = shardBytes.Length + secondShard.Length + thirdShard.Length - 1L;
            var constrainedService = new PlayerCatalogDistributionService(http, directory, File.Delete, protectedAndIncomingBytes);

            var updated = await constrainedService.UpdateAsync();

            Assert.True(updated.Changed);
            Assert.Equal(9, updated.Catalog.DistributionRevision);
            Assert.Equal(9, (await constrainedService.LoadCachedAsync())!.DistributionRevision);
            Assert.False(File.Exists(Path.Combine(directory, "shards", Convert.ToHexString(SHA256.HashData(thirdShard)).ToLowerInvariant() + ".json")));
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true); }
    }

    [Fact]
    public async Task Oversized_cached_shard_is_refetched_and_replaced()
    {
        var (manifest, shardPath, shardBytes) = Fixture();
        var handler = new FixtureHandler(manifest, shardPath, shardBytes);
        using var http = new HttpClient(handler);
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            var shardCache = Path.Combine(directory, "shards");
            Directory.CreateDirectory(shardCache);
            var hash = Convert.ToHexString(SHA256.HashData(shardBytes)).ToLowerInvariant();
            await File.WriteAllBytesAsync(Path.Combine(shardCache, hash + ".json"), new byte[512 * 1024 + 1]);

            var result = await new PlayerCatalogDistributionService(http, directory).UpdateAsync();

            Assert.Equal(7, result.Catalog.DistributionRevision);
            Assert.Equal(1, handler.ShardRequests);
            Assert.Equal(shardBytes, await File.ReadAllBytesAsync(Path.Combine(shardCache, hash + ".json")));
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true); }
    }

    [Fact]
    public async Task Oversized_active_shard_is_replaced_without_blocking_generation_recovery()
    {
        var (manifest, shardPath, shardBytes) = Fixture();
        var handler = new FixtureHandler(manifest, shardPath, shardBytes);
        using var http = new HttpClient(handler);
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            var service = new PlayerCatalogDistributionService(http, directory);
            var active = await service.UpdateAsync();
            var hash = Convert.ToHexString(SHA256.HashData(shardBytes)).ToLowerInvariant();
            var cachedPath = Path.Combine(directory, "shards", hash + ".json");
            await File.WriteAllBytesAsync(cachedPath, new byte[512 * 1024 + 1]);
            handler.Revision = 8;
            handler.ResetCounters();

            var recovered = await service.UpdateAsync();

            Assert.Equal(7, active.Catalog.DistributionRevision);
            Assert.Equal(8, recovered.Catalog.DistributionRevision);
            Assert.Equal(shardBytes, await File.ReadAllBytesAsync(cachedPath));
            Assert.Equal(1, handler.ShardRequests);
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true); }
    }

    [Fact]
    public async Task Mutated_returned_catalog_is_not_reused_for_a_later_generation()
    {
        var (manifest, shardPath, shardBytes) = Fixture();
        var handler = new FixtureHandler(manifest, shardPath, shardBytes);
        using var http = new HttpClient(handler);
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            var service = new PlayerCatalogDistributionService(http, directory);
            var first = await service.UpdateAsync();
            first.Catalog.Players[0].Sources.Add(new PlayerSource
            {
                Publisher = "Mutated in memory", Url = "https://example.test/mutated", Fields = ["nameJa"]
            });
            handler.Revision = 8;

            var updated = await service.UpdateAsync();

            Assert.Equal("Fixture", Assert.Single(updated.Catalog.Players[0].Sources).Publisher);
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
    public async Task RejectsExternalLeagueOneIdThatDisagreesWithCanonicalId()
    {
        var (manifest, shardPath, shardBytes) = Fixture(inconsistentExternalId: true);
        var handler = new FixtureHandler(manifest, shardPath, shardBytes);
        using var http = new HttpClient(handler);
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            var service = new PlayerCatalogDistributionService(http, directory);
            await Assert.ThrowsAsync<InvalidDataException>(() => service.UpdateAsync());
            Assert.Null(await service.LoadCachedAsync());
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

    [Theory]
    [InlineData("revision")]
    [InlineData("team-row")]
    [InlineData("category-code")]
    [InlineData("missing-category-definitions")]
    [InlineData("duplicate-category-definitions")]
    public async Task Malformed_but_hash_consistent_current_manifest_falls_back_to_previous(string shape)
    {
        var (manifest, shardPath, shardBytes) = Fixture();
        var handler = new FixtureHandler(manifest, shardPath, shardBytes);
        using var http = new HttpClient(handler);
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            var service = new PlayerCatalogDistributionService(http, directory);
            await service.UpdateAsync();
            handler.Revision = 8;
            await service.UpdateAsync();
            var envelopePath = Path.Combine(directory, "player-data-v2-current.json");
            var envelope = JsonNode.Parse(await File.ReadAllTextAsync(envelopePath))!;
            var currentManifest = JsonNode.Parse(envelope["manifestJson"]!.GetValue<string>())!;
            switch (shape)
            {
                case "revision": currentManifest["revision"] = "8"; break;
                case "team-row": currentManifest["teams"]![0] = 5; break;
                case "category-code": currentManifest["categoryDefinitions"]!["2026-27"]![0] = 5; break;
                case "missing-category-definitions": currentManifest.AsObject().Remove("categoryDefinitions"); break;
            }
            var manifestJson = currentManifest.ToJsonString();
            if (shape == "duplicate-category-definitions")
            {
                var definitions = currentManifest["categoryDefinitions"]!.ToJsonString();
                manifestJson = manifestJson.Replace(definitions, definitions[..^1] + "," + definitions[1..], StringComparison.Ordinal);
            }
            envelope["manifestJson"] = manifestJson;
            envelope["manifestSha256"] = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(manifestJson))).ToLowerInvariant();
            await File.WriteAllTextAsync(envelopePath, envelope.ToJsonString());

            var recovered = await service.LoadCachedAsync();

            Assert.Equal(7, recovered!.DistributionRevision);
            var retry = await service.UpdateAsync();
            Assert.Equal(8, retry.Catalog.DistributionRevision);
            Assert.True(retry.Changed);
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true); }
    }

    [Fact]
    public async Task Post_activation_cleanup_failure_returns_the_committed_generation()
    {
        var (manifest, shardPath, shardBytes) = Fixture();
        var handler = new FixtureHandler(manifest, shardPath, shardBytes);
        using var http = new HttpClient(handler);
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        var orphan = Path.Combine(directory, "shards", "orphan.json");
        try
        {
            var service = new PlayerCatalogDistributionService(http, directory, path =>
            {
                if (string.Equals(path, orphan, StringComparison.Ordinal))
                {
                    throw new IOException("Injected post-activation cleanup failure.");
                }
                File.Delete(path);
            });
            await service.UpdateAsync();
            await File.WriteAllTextAsync(orphan, "orphan");
            handler.Revision = 8;

            var result = await service.UpdateAsync();

            Assert.Equal(8, result.Catalog.DistributionRevision);
            Assert.True(result.Changed);
            Assert.Equal(8, (await service.LoadCachedAsync())!.DistributionRevision);
            Assert.True(File.Exists(orphan));
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true); }
    }

    [Fact]
    public async Task Envelope_catalog_hash_mismatch_falls_back_to_previous_generation()
    {
        var (manifest, shardPath, shardBytes) = Fixture();
        var handler = new FixtureHandler(manifest, shardPath, shardBytes);
        using var http = new HttpClient(handler);
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            var service = new PlayerCatalogDistributionService(http, directory);
            await service.UpdateAsync();
            handler.Revision = 8;
            await service.UpdateAsync();
            var currentPath = Path.Combine(directory, "player-data-v2-current.json");
            var envelope = JsonNode.Parse(await File.ReadAllTextAsync(currentPath))!;
            envelope["catalogSha256"] = new string('0', 64);
            await File.WriteAllTextAsync(currentPath, envelope.ToJsonString());

            var recovered = await service.LoadCachedAsync();

            Assert.Equal(7, recovered!.DistributionRevision);
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true); }
    }

    [Theory]
    [InlineData("categoryDefinitions")]
    [InlineData("legacyCategoryCodes")]
    [InlineData("seasonList")]
    public async Task Hash_consistent_null_definitions_in_current_fall_back_to_previous_and_allow_retry(string nullShape)
    {
        var (manifest, shardPath, shardBytes) = Fixture();
        var handler = new FixtureHandler(manifest, shardPath, shardBytes);
        using var http = new HttpClient(handler);
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            var service = new PlayerCatalogDistributionService(http, directory);
            await service.UpdateAsync();
            handler.Revision = 8;
            await service.UpdateAsync();
            var currentPath = Path.Combine(directory, "player-data-v2-current.json");
            var envelope = JsonNode.Parse(await File.ReadAllTextAsync(currentPath))!;
            var malformedCatalog = JsonNode.Parse(envelope["catalogJson"]!.GetValue<string>())!;
            if (nullShape == "seasonList") malformedCatalog["categoryDefinitions"]!["2026-27"] = null;
            else malformedCatalog[nullShape] = null;
            envelope["catalogJson"] = malformedCatalog.ToJsonString();
            envelope["catalogSha256"] = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
                envelope["catalogJson"]!.GetValue<string>()))).ToLowerInvariant();
            await File.WriteAllTextAsync(currentPath, envelope.ToJsonString());

            Assert.Equal(7, (await service.LoadCachedAsync())!.DistributionRevision);
            Assert.Equal(7, (await PlayerCatalogDistributionService.LoadCachedCatalogAsync(directory))!.DistributionRevision);
            handler.Revision = 9;
            Assert.Equal(9, (await service.UpdateAsync()).Catalog.DistributionRevision);
            Assert.Equal(9, (await service.LoadCachedAsync())!.DistributionRevision);
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true); }
    }

    [Fact]
    public async Task Http_timeout_keeps_the_previous_generation_readable()
    {
        var (manifest, shardPath, shardBytes) = Fixture();
        var handler = new FixtureHandler(manifest, shardPath, shardBytes);
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        using var initialHttp = new HttpClient(handler);
        try
        {
            var initialService = new PlayerCatalogDistributionService(initialHttp, directory);
            await initialService.UpdateAsync();
            handler.Revision = 8;
            handler.ManifestDelayMilliseconds = 500;
            using var timeoutHttp = new HttpClient(handler) { Timeout = TimeSpan.FromMilliseconds(100) };
            var timeoutService = new PlayerCatalogDistributionService(timeoutHttp, directory);

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => timeoutService.UpdateAsync());

            Assert.Equal(7, (await timeoutService.LoadCachedAsync())!.DistributionRevision);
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
            await Assert.ThrowsAsync<PlayerCatalogRevisionRollbackException>(() => service.UpdateAsync());
            Assert.Equal(8, (await service.LoadCachedAsync())!.DistributionRevision);
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true); }
    }

    [Fact]
    public async Task Same_revision_with_different_manifest_is_rejected_without_losing_active_generation()
    {
        var (manifest, shardPath, shardBytes) = Fixture();
        var handler = new FixtureHandler(manifest, shardPath, shardBytes);
        using var http = new HttpClient(handler);
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            var service = new PlayerCatalogDistributionService(http, directory);
            await service.UpdateAsync();
            var (differentManifest, differentPath, differentShard) = Fixture(changed: true);
            handler.ReplaceGeneration(differentManifest, differentPath, differentShard);

            var error = await Assert.ThrowsAsync<InvalidDataException>(() => service.UpdateAsync());

            Assert.Contains("same player data revision", error.Message, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(7, (await service.LoadCachedAsync())!.DistributionRevision);
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true); }
    }

    [Fact]
    public async Task Missing_manifest_after_v2_install_preserves_active_generation()
    {
        var (manifest, shardPath, shardBytes) = Fixture();
        var handler = new FixtureHandler(manifest, shardPath, shardBytes);
        using var http = new HttpClient(handler);
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        try
        {
            var service = new PlayerCatalogDistributionService(http, directory);
            await service.UpdateAsync();
            handler.Revision = 8;
            await service.UpdateAsync();
            var currentPath = Path.Combine(directory, "player-data-v2-current.json");
            var previousPath = Path.Combine(directory, "player-data-v2-previous.json");
            var markerPath = Path.Combine(directory, "player-data-v2-installed");
            var currentBefore = await File.ReadAllBytesAsync(currentPath);
            var previousBefore = await File.ReadAllBytesAsync(previousPath);
            var markerBefore = await File.ReadAllBytesAsync(markerPath);
            handler.ManifestStatus = System.Net.HttpStatusCode.NotFound;

            await Assert.ThrowsAsync<PlayerCatalogDistributionUnavailableException>(() => service.UpdateAsync());

            Assert.Equal(currentBefore, await File.ReadAllBytesAsync(currentPath));
            Assert.Equal(previousBefore, await File.ReadAllBytesAsync(previousPath));
            Assert.Equal(markerBefore, await File.ReadAllBytesAsync(markerPath));
            Assert.Equal(8, (await service.LoadCachedAsync())!.DistributionRevision);
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true); }
    }

    private static (string Manifest, string Path, byte[] Shard) Fixture(bool changed = false, string category = "A-2",
        bool inconsistentExternalId = false)
    {
        const string season = "2026-27";
        var player = new
        {
            playerId = "fixture-1", leagueOnePlayerId = "1", currentTeamId = "100", currentTeamName = "Fixture RFC",
            division = "DIV1", lifecycleStatus = "active", externalIds = new Dictionary<string, string> { ["leagueone"] = inconsistentExternalId ? "different-id" : "1" },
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
        public int ManifestDelayMilliseconds { get; set; } = 50;
        public System.Net.HttpStatusCode? ManifestStatus { get; set; }
        public int Revision { get; set; } = 7;
        public void ResetCounters() { ManifestRequests = 0; ShardRequests = 0; }
        public void ReplaceGeneration(string newManifest, string newPath, byte[] newShard)
        { _manifest = newManifest; _path = newPath; _shard = newShard; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.RequestUri == PlayerCatalogDistributionService.DefaultManifestUri)
            {
                ManifestRequests++;
                if (ManifestStatus is { } status)
                    return Task.FromResult(new HttpResponseMessage(status) { RequestMessage = request });
                var json = _manifest.Replace("\"revision\":7", $"\"revision\":{Revision}", StringComparison.Ordinal);
                return RespondAsync(json, request, cancellationToken, ManifestDelayMilliseconds);
            }
            if (request.RequestUri!.AbsolutePath.EndsWith(_path, StringComparison.Ordinal))
            {
                ShardRequests++;
                var bytes = Tamper ? _shard.Concat(new byte[] { 0 }).ToArray() : _shard;
                return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK) { Content = new ByteArrayContent(bytes), RequestMessage = request });
            }
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.NotFound) { RequestMessage = request });
        }

        private static async Task<HttpResponseMessage> RespondAsync(string json, HttpRequestMessage request,
            CancellationToken cancellationToken, int delayMilliseconds)
        {
            await Task.Delay(delayMilliseconds, cancellationToken);
            return new HttpResponseMessage(System.Net.HttpStatusCode.OK)
                { Content = new StringContent(json, Encoding.UTF8, "application/json"), RequestMessage = request };
        }
    }

    private sealed class CandidateReleaseHandler(string releaseRoot) : HttpMessageHandler
    {
        private const string ReleaseUrlPrefix = "/tksapec/OneRugbyNavi2/player-data/player-data/";
        private readonly string _releaseRoot = Path.GetFullPath(releaseRoot);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri?.AbsolutePath;
            if (path is null || !path.StartsWith(ReleaseUrlPrefix, StringComparison.Ordinal))
                return new HttpResponseMessage(System.Net.HttpStatusCode.NotFound) { RequestMessage = request };

            var relativePath = Uri.UnescapeDataString(path[ReleaseUrlPrefix.Length..]);
            var fullPath = Path.GetFullPath(Path.Combine(_releaseRoot, relativePath.Replace('/', Path.DirectorySeparatorChar)));
            if (!fullPath.StartsWith(_releaseRoot + Path.DirectorySeparatorChar, StringComparison.Ordinal) || !File.Exists(fullPath))
                return new HttpResponseMessage(System.Net.HttpStatusCode.NotFound) { RequestMessage = request };

            var bytes = await File.ReadAllBytesAsync(fullPath, cancellationToken);
            return new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(bytes),
                RequestMessage = request
            };
        }
    }
}

public sealed class CandidatePlayerDataFactAttribute : FactAttribute
{
    public const string ManifestEnvironmentVariable = "ONERUGBY_PLAYER_DATA_CANDIDATE_MANIFEST";

    public CandidatePlayerDataFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(ManifestEnvironmentVariable)))
            Skip = $"Set {ManifestEnvironmentVariable} to a local review manifest to run this integration test.";
    }
}
