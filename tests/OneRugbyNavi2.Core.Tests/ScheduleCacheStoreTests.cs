using Xunit;

namespace Microsoft.Maui.Storage
{
    public static class FileSystem
    {
        public static string AppDataDirectory { get; } = Path.Combine(Path.GetTempPath(), "OneRugbyNavi2-tests-" + Guid.NewGuid().ToString("N"));
        public static int FailNextPackageOpen;
        public static string ManifestContent = "";
        public static string? FailPackagePath;
        public static Task<Stream> OpenAppPackageFileAsync(string path)
        {
            if (Interlocked.Exchange(ref FailNextPackageOpen, 0) != 0) throw new IOException("Simulated package read failure.");
            if (path == FailPackagePath) throw new IOException("Simulated asset read failure.");
            return Task.FromResult<Stream>(path == "cache_manifest.txt"
                ? new MemoryStream(System.Text.Encoding.UTF8.GetBytes(ManifestContent))
                : path == "cache/test-asset.bin"
                    ? new MemoryStream([1, 2, 3, 4])
                    : File.OpenRead(Path.Combine("Fixtures", path)));
        }
    }
}

namespace OneRugbyNavi2.Core.Tests
{
    public sealed class ScheduleCacheStoreTests
    {
        static ScheduleCacheStoreTests()
        {
            Directory.CreateDirectory(Microsoft.Maui.Storage.FileSystem.AppDataDirectory);
            ScheduleCacheStore.Configure(new OneRugbyNavi2.Infrastructure.ScheduleSqliteRepository(
                Path.Combine(Microsoft.Maui.Storage.FileSystem.AppDataDirectory, "schedule-user-v1.db")),
                Microsoft.Maui.Storage.FileSystem.AppDataDirectory);
        }

        [Fact]
        public async Task Legacy_json_cache_is_imported_by_internal_season_key_and_file_is_retained()
        {
            var key = (1980 + Random.Shared.Next(20)).ToString();
            var path = ScheduleCacheStore.GetCachePath(key, key + " legacy label");
            Directory.CreateDirectory(Microsoft.Maui.Storage.FileSystem.AppDataDirectory);
            var payload = new ScheduleCachePayload
            {
                CacheVersion = 3, SavedAt = DateTimeOffset.UtcNow, SeasonKey = key, SeasonLabel = key + "-" + ((int.Parse(key) + 1) % 100).ToString("00") + "シーズン",
                Div1 = [new ScheduleFetcher.Item { SeasonKey = key, SeasonLabel = "valid", Home = "A", Away = "B" }]
            };
            await File.WriteAllTextAsync(path, System.Text.Json.JsonSerializer.Serialize(payload));
            var loaded = await ScheduleCacheStore.LoadAsync(key, payload.SeasonLabel);
            Assert.NotNull(loaded);
            Assert.Single(loaded.Div1);
            Assert.True(File.Exists(path));
        }

        [Theory]
        [InlineData("not-json", ScheduleCacheLoadStatus.CorruptData)]
        [InlineData("{\"CacheVersion\":999,\"SeasonKey\":\"KEY\",\"SeasonLabel\":\"label\"}", ScheduleCacheLoadStatus.UnsupportedSchema)]
        public async Task Legacy_cache_failures_are_classified_and_original_file_is_preserved(string json, ScheduleCacheLoadStatus expected)
        {
            var key = (3000 + Random.Shared.Next(1000)).ToString();
            var path = ScheduleCacheStore.GetCachePath(key, key);
            Directory.CreateDirectory(Microsoft.Maui.Storage.FileSystem.AppDataDirectory);
            await File.WriteAllTextAsync(path, json.Replace("KEY", key, StringComparison.Ordinal));

            var loaded = await ScheduleCacheStore.LoadWithStatusAsync(key, key);

            Assert.Equal(expected, loaded.Status);
            Assert.Null(loaded.Data);
            Assert.True(File.Exists(path));
        }

        [Fact]
        public async Task Missing_cache_is_distinguished_from_valid_empty_data()
        {
            var missingKey = (3000 + Random.Shared.Next(1000)).ToString();
            var missing = await ScheduleCacheStore.LoadWithStatusAsync(missingKey, missingKey);
            Assert.Equal(ScheduleCacheLoadStatus.NotFound, missing.Status);

            var validKey = (3000 + Random.Shared.Next(1000)).ToString();
            await ScheduleCacheStore.SaveAsync(validKey, validKey, [], [], [], [], [], DateTimeOffset.UtcNow);
            var valid = await ScheduleCacheStore.LoadWithStatusAsync(validKey, validKey);
            Assert.Equal(ScheduleCacheLoadStatus.Available, valid.Status);
            Assert.NotNull(valid.Data);
            Assert.Empty(valid.Data.Div1);
        }

        [Fact]
        public async Task Partial_cache_round_trips_and_full_refresh_clears_partial_flag()
        {
            var key = (1900 + Random.Shared.Next(100)).ToString();
            var date = DateTimeOffset.UtcNow;
            var matches = new[] { new ScheduleFetcher.Item { Home = "Team A", Away = "Team B" } };
            try
            {
                await ScheduleCacheStore.SaveAsync(key, key, matches, [], [], [], [], date, isPartial: true);
                var partial = await ScheduleCacheStore.LoadAsync(key, key);
                Assert.NotNull(partial);
                Assert.True(partial.IsPartial);
                Assert.Single(partial.Div1);

                await ScheduleCacheStore.SaveAsync(key, key, matches, [], [], [], [], date, isPartial: false);
                var full = await ScheduleCacheStore.LoadAsync(key, key);
                Assert.NotNull(full);
                Assert.False(full.IsPartial);
            }
            finally { }
        }

        [Fact]
        public async Task Partial_refresh_keeps_fresh_rows_when_persisting_cache_merge()
        {
            var key = (2000 + Random.Shared.Next(100)).ToString();
            var fresh = new ScheduleFetcher.Item { SeasonStartYear = 2026, Home = "Fresh A", Away = "Fresh B", Date = "12月2日" };
            var cached = new ScheduleFetcher.Item { SeasonStartYear = 2026, Home = "Cached A", Away = "Cached B", Date = "12月3日" };
            try
            {
                var merged = ScheduleFetcher.SelectDivisionWithCache([fresh], [cached], "annual page failed");
                await ScheduleCacheStore.SaveAsync(key, key, merged, [], [], [], [], DateTimeOffset.UtcNow, isPartial: true);

                var loaded = await ScheduleCacheStore.LoadAsync(key, key);

                Assert.NotNull(loaded);
                Assert.True(loaded.IsPartial);
                Assert.Contains(loaded.Div1, item => item.Home == "Fresh A");
                Assert.Contains(loaded.Div1, item => item.Home == "Cached A");
            }
            finally { }
        }
    }

    public sealed class LeagueOneDatabaseConcurrencyTests
    {
        private static LeagueOneDatabase CreateDatabase()
            => new(Path.Combine(Microsoft.Maui.Storage.FileSystem.AppDataDirectory, "OneRugbyNavi2"),
                Microsoft.Maui.Storage.FileSystem.OpenAppPackageFileAsync);

        [Fact]
        public async Task Concurrent_initializations_do_not_collide_on_seed_file()
        {
            var database = CreateDatabase();
            await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => database.InitializeAsync()));
            Assert.True(File.Exists(database.GetDatabasePath()));
        }

        [Fact]
        public async Task Initialization_can_retry_after_package_read_failure()
        {
            var database = CreateDatabase();
            Microsoft.Maui.Storage.FileSystem.FailNextPackageOpen = 1;
            await Assert.ThrowsAsync<IOException>(() => database.InitializeAsync());
            await database.InitializeAsync().WaitAsync(TimeSpan.FromSeconds(10));
            Assert.True(File.Exists(database.GetDatabasePath()));
        }

        [Fact]
        public async Task Invalid_replacement_seed_preserves_user_data_and_allows_safe_retry()
        {
            var root = Path.Combine(Path.GetTempPath(), "leagueone-preservation-" + Guid.NewGuid().ToString("N"));
            var invalidSeed = false;
            Task<Stream> OpenPackage(string path) => Task.FromResult<Stream>(path == "cache_manifest.txt"
                ? new MemoryStream()
                : invalidSeed ? new MemoryStream([0, 1, 2, 3]) : File.OpenRead(Path.Combine("Fixtures", path)));
            try
            {
                var initial = new LeagueOneDatabase(root, OpenPackage);
                await initial.InitializeAsync();
                await using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={initial.GetDatabasePath()}"))
                {
                    await connection.OpenAsync();
                    await using var command = connection.CreateCommand();
                    command.CommandText = "CREATE TABLE preservation_probe(value TEXT NOT NULL); INSERT INTO preservation_probe VALUES ('keep-me');";
                    await command.ExecuteNonQueryAsync();
                }
                var originalHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
                    await File.ReadAllBytesAsync(initial.GetDatabasePath())));

                invalidSeed = true;
                var failingReplacement = new LeagueOneDatabase(root, OpenPackage);
                await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() => failingReplacement.InitializeAsync());
                Assert.Equal(originalHash, Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
                    await File.ReadAllBytesAsync(initial.GetDatabasePath()))));

                invalidSeed = false;
                await new LeagueOneDatabase(root, OpenPackage).InitializeAsync();
                Assert.Equal(originalHash, Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
                    await File.ReadAllBytesAsync(initial.GetDatabasePath()))));
                await using var verify = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={initial.GetDatabasePath()}");
                await verify.OpenAsync();
                await using var verifyCommand = verify.CreateCommand();
                verifyCommand.CommandText = "SELECT value FROM preservation_probe";
                Assert.Equal("keep-me", await verifyCommand.ExecuteScalarAsync());
            }
            finally { if (Directory.Exists(root)) Directory.Delete(root, recursive: true); }
        }

        [Fact]
        public async Task Missing_cache_marker_replaces_an_incomplete_existing_asset()
        {
            var database = CreateDatabase();
            var cacheDirectory = Path.Combine(database.AppDataRoot, "cache");
            var assetPath = Path.Combine(cacheDirectory, "test-asset.bin");
            var markerPath = Path.Combine(cacheDirectory, ".cache_seed_version");
            Directory.CreateDirectory(cacheDirectory);
            await File.WriteAllBytesAsync(assetPath, [9]);
            File.Delete(markerPath);
            Microsoft.Maui.Storage.FileSystem.ManifestContent = "cache/test-asset.bin\n";
            try
            {
                await database.InitializeAsync();
                Assert.Equal(new byte[] { 1, 2, 3, 4 }, await File.ReadAllBytesAsync(assetPath));
                Assert.True(File.Exists(markerPath));
            }
            finally
            {
                Microsoft.Maui.Storage.FileSystem.ManifestContent = "";
            }
        }

        [Fact]
        public async Task Failed_forced_refresh_invalidates_marker_and_retries_assets()
        {
            var database = CreateDatabase();
            var cacheDirectory = Path.Combine(database.AppDataRoot, "cache");
            var assetPath = Path.Combine(cacheDirectory, "test-asset.bin");
            var markerPath = Path.Combine(cacheDirectory, ".cache_seed_version");
            Microsoft.Maui.Storage.FileSystem.ManifestContent = "cache/test-asset.bin\n";
            try
            {
                await database.InitializeAsync();
                await File.WriteAllBytesAsync(database.GetDatabasePath(), [0, 1, 2]);
                await File.WriteAllBytesAsync(assetPath, [9]);
                Microsoft.Maui.Storage.FileSystem.FailPackagePath = "cache/test-asset.bin";
                await Assert.ThrowsAsync<IOException>(() => database.InitializeAsync());
                Assert.False(File.Exists(markerPath));

                Microsoft.Maui.Storage.FileSystem.FailPackagePath = null;
                await database.InitializeAsync();
                Assert.Equal(new byte[] { 1, 2, 3, 4 }, await File.ReadAllBytesAsync(assetPath));
                Assert.True(File.Exists(markerPath));
            }
            finally
            {
                Microsoft.Maui.Storage.FileSystem.FailPackagePath = null;
                Microsoft.Maui.Storage.FileSystem.ManifestContent = "";
            }
        }
    }
}
