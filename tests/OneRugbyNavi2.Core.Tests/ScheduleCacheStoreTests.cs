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

[CollectionDefinition("Shared AppData", DisableParallelization = true)]
public sealed class SharedAppDataCollection : ICollectionFixture<SharedAppDataCleanupFixture> { }

public sealed class SharedAppDataCleanupFixture : IAsyncLifetime
{
    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync()
    {
        var ownedRoot = Microsoft.Maui.Storage.FileSystem.AppDataDirectory;
        if (Path.GetFileName(ownedRoot).StartsWith("OneRugbyNavi2-tests-", StringComparison.Ordinal) && Directory.Exists(ownedRoot))
        {
            using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={Path.Combine(ownedRoot, "schedule-user-v1.db")}"))
                Microsoft.Data.Sqlite.SqliteConnection.ClearPool(connection);
            try { Directory.Delete(ownedRoot, recursive: true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        return Task.CompletedTask;
    }
}

namespace OneRugbyNavi2.Core.Tests
{
    [Collection("Shared AppData")]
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

        [Fact]
        public async Task Cache_delete_removes_legacy_import_source_before_sqlite_and_does_not_resurrect_it()
        {
            const string seasonKey = "2051";
            var seasonLabel = SeasonCatalog.ToSeasonLabel(seasonKey);
            var match = new ScheduleFetcher.Item
            {
                SeasonKey = seasonKey, SeasonLabel = seasonLabel, SeasonStartYear = 2051, CategoryCode = "D1",
                Division = "DIV1", Home = "Home RFC", Away = "Away RFC", MatchId = "delete-probe"
            };
            await ScheduleCacheStore.SaveAsync(seasonKey, seasonLabel, [match], [], [], [], [], DateTimeOffset.UtcNow);
            var legacyPath = ScheduleCacheStore.GetCachePath(seasonKey, seasonLabel);
            Directory.CreateDirectory(Microsoft.Maui.Storage.FileSystem.AppDataDirectory);
            await File.WriteAllTextAsync(legacyPath, System.Text.Json.JsonSerializer.Serialize(new
            {
                CacheVersion = 3, SavedAt = DateTimeOffset.UtcNow, IsPartial = false, SeasonLabel = seasonLabel,
                SeasonKey = seasonKey, Div1 = new[] { match }, Div2 = Array.Empty<ScheduleFetcher.Item>(),
                Div3 = Array.Empty<ScheduleFetcher.Item>()
            }));

            var originalDelete = ScheduleCacheStore.LegacyFileDeleteForTests;
            try
            {
                ScheduleCacheStore.LegacyFileDeleteForTests = _ => throw new IOException("Injected legacy file delete failure.");
                Assert.False(await ScheduleCacheStore.DeleteAsync());
                Assert.True(File.Exists(legacyPath));
                Assert.Equal("delete-probe", Assert.Single((await ScheduleCacheStore.LoadAsync(seasonKey, seasonLabel))!.Div1).MatchId);
            }
            finally { ScheduleCacheStore.LegacyFileDeleteForTests = originalDelete; }

            Assert.True(await ScheduleCacheStore.DeleteAsync());
            Assert.False(File.Exists(legacyPath));
            Assert.Null(await ScheduleCacheStore.LoadAsync(seasonKey, seasonLabel));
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

        private static void DeleteOwnedDatabaseRoot(string root)
        {
            if (!Directory.Exists(root)) return;

            using (var connection = new Microsoft.Data.Sqlite.SqliteConnection(
                $"Data Source={Path.Combine(root, LeagueOneDatabase.DatabaseFileName)}"))
                Microsoft.Data.Sqlite.SqliteConnection.ClearPool(connection);

            Directory.Delete(root, recursive: true);
        }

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
                await using (var connection = new Microsoft.Data.Sqlite.SqliteConnection(
                    $"Data Source={initial.GetDatabasePath()};Pooling=False"))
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
                var invalidSeedError = await Assert.ThrowsAsync<InvalidDataException>(() => failingReplacement.InitializeAsync());
                Assert.IsType<Microsoft.Data.Sqlite.SqliteException>(invalidSeedError.InnerException);
                Assert.Equal(originalHash, Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
                    await File.ReadAllBytesAsync(initial.GetDatabasePath()))));

                invalidSeed = false;
                await new LeagueOneDatabase(root, OpenPackage).InitializeAsync();
                Assert.Equal(originalHash, Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
                    await File.ReadAllBytesAsync(initial.GetDatabasePath()))));
                await using var verify = new Microsoft.Data.Sqlite.SqliteConnection(
                    $"Data Source={initial.GetDatabasePath()};Pooling=False");
                await verify.OpenAsync();
                await using var verifyCommand = verify.CreateCommand();
                verifyCommand.CommandText = "SELECT value FROM preservation_probe";
                Assert.Equal("keep-me", await verifyCommand.ExecuteScalarAsync());
            }
            finally { DeleteOwnedDatabaseRoot(root); }
        }

        [Fact]
        public async Task Invalid_first_seed_is_not_installed_as_the_database()
        {
            var root = Path.Combine(Path.GetTempPath(), "leagueone-first-seed-" + Guid.NewGuid().ToString("N"));
            var invalidSeed = true;
            Task<Stream> OpenPackage(string path) => Task.FromResult<Stream>(path == "cache_manifest.txt"
                ? new MemoryStream()
                : invalidSeed ? new MemoryStream([0, 1, 2, 3]) : File.OpenRead(Path.Combine("Fixtures", path)));
            try
            {
                var database = new LeagueOneDatabase(root, OpenPackage);

                await Assert.ThrowsAsync<InvalidDataException>(() => database.InitializeAsync());

                Assert.False(File.Exists(database.GetDatabasePath()));
                invalidSeed = false;
                await new LeagueOneDatabase(root, OpenPackage).InitializeAsync();
                Assert.True(File.Exists(database.GetDatabasePath()));
                Assert.True((await new LeagueOneDatabase(root, OpenPackage).GetSummaryAsync()).Teams > 0);
            }
            finally { DeleteOwnedDatabaseRoot(root); }
        }

        [Theory]
        [InlineData("DROP TABLE matches;")]
        [InlineData("ALTER TABLE matches RENAME COLUMN home_team_text TO home_text;")]
        [InlineData("UPDATE app_settings SET value='2' WHERE key='database_schema_version';")]
        [InlineData("DELETE FROM app_settings WHERE key='builder_version';")]
        public async Task Physically_valid_but_logically_incompatible_seed_is_rejected(string mutation)
        {
            var root = Path.Combine(Path.GetTempPath(), "leagueone-invalid-schema-" + Guid.NewGuid().ToString("N"));
            var seed = Path.Combine(Path.GetTempPath(), "leagueone-invalid-schema-seed-" + Guid.NewGuid().ToString("N") + ".db");
            File.Copy(Path.Combine("Fixtures", LeagueOneDatabase.SeedDatabaseFileName), seed);
            try
            {
                await using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={seed};Pooling=False"))
                {
                    await connection.OpenAsync();
                    await using var command = connection.CreateCommand();
                    command.CommandText = mutation;
                    await command.ExecuteNonQueryAsync();
                }
                Task<Stream> OpenPackage(string path) => Task.FromResult<Stream>(path == "cache_manifest.txt"
                    ? new MemoryStream()
                    : File.OpenRead(seed));

                await Assert.ThrowsAsync<InvalidDataException>(() => new LeagueOneDatabase(root, OpenPackage).InitializeAsync());
                Assert.False(File.Exists(Path.Combine(root, LeagueOneDatabase.DatabaseFileName)));
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
                if (File.Exists(seed)) File.Delete(seed);
            }
        }

        [Fact]
        public async Task Invalid_backup_is_not_restored_when_database_file_is_missing()
        {
            var root = Path.Combine(Path.GetTempPath(), "leagueone-invalid-backup-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            var backup = Path.Combine(root, "leagueone.db.backup-20261203000000000-invalid.db");
            File.Copy(Path.Combine("Fixtures", LeagueOneDatabase.SeedDatabaseFileName), backup);
            try
            {
                await using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={backup};Pooling=False"))
                {
                    await connection.OpenAsync();
                    await using var command = connection.CreateCommand();
                    command.CommandText = "DROP TABLE matches;";
                    await command.ExecuteNonQueryAsync();
                }
                var backupHash = await FileHashAsync(backup);
                var database = new LeagueOneDatabase(root, OpenFixturePackage);
                await database.InitializeAsync();
                Assert.True((await database.GetSummaryAsync()).Teams > 0);
                Assert.True(File.Exists(backup));
                Assert.Equal(backupHash, await FileHashAsync(backup));
            }
            finally { DeleteOwnedDatabaseRoot(root); }
        }

        [Fact]
        public async Task Backup_copy_failure_keeps_old_database_and_retryable_seed()
        {
            var root = Path.Combine(Path.GetTempPath(), "leagueone-backup-failure-" + Guid.NewGuid().ToString("N"));
            var updatedSeed = Path.Combine(Path.GetTempPath(), "leagueone-new-seed-" + Guid.NewGuid().ToString("N") + ".db");
            var packageSeed = Path.Combine("Fixtures", LeagueOneDatabase.SeedDatabaseFileName);
            try
            {
                var initial = new LeagueOneDatabase(root, OpenFixturePackage);
                await initial.InitializeAsync();
                await AddPreservationProbeAsync(initial.GetDatabasePath(), "keep-on-backup-failure");
                var originalHash = await FileHashAsync(initial.GetDatabasePath());
                await CreateNewerSeedAsync(packageSeed, updatedSeed, "2026-06-01T00:00:00+00:00");
                Task<Stream> OpenUpdatedPackage(string path) => path == "cache_manifest.txt"
                    ? Task.FromResult<Stream>(new MemoryStream())
                    : Task.FromResult<Stream>(File.OpenRead(updatedSeed));
                var replacementOperations = new ReplacementFileOperations(
                    (source, destination) =>
                    {
                        File.WriteAllBytes(destination, [0, 1, 2]);
                        throw new IOException("Simulated interrupted backup copy.");
                    },
                    (source, destination) => File.Move(source, destination, overwrite: true),
                    (source, destination) => File.Move(source, destination));
                var failing = new LeagueOneDatabase(root, OpenUpdatedPackage, replacementOperations);

                await Assert.ThrowsAsync<IOException>(() => failing.InitializeAsync());

                Assert.Equal(originalHash, await FileHashAsync(initial.GetDatabasePath()));
                Assert.Empty(Directory.EnumerateFiles(root, "leagueone.db.backup-*.db"));
                Assert.Empty(Directory.EnumerateFiles(root, "leagueone.db.backup-*.tmp-*"));

                await new LeagueOneDatabase(root, OpenUpdatedPackage).InitializeAsync();
                Assert.True(await BackupContainsProbeAsync(Directory.EnumerateFiles(root, "leagueone.db.backup-*.db").Single(),
                    "keep-on-backup-failure"));
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
                if (File.Exists(updatedSeed)) File.Delete(updatedSeed);
            }
        }

        [Fact]
        public async Task Failed_replace_and_restore_keep_valid_backup_for_new_instance_recovery()
        {
            var root = Path.Combine(Path.GetTempPath(), "leagueone-restore-failure-" + Guid.NewGuid().ToString("N"));
            var updatedSeed = Path.Combine(Path.GetTempPath(), "leagueone-new-seed-" + Guid.NewGuid().ToString("N") + ".db");
            try
            {
                var initial = new LeagueOneDatabase(root, OpenFixturePackage);
                await initial.InitializeAsync();
                var markerPath = Path.Combine(root, "cache", ".cache_seed_version");
                var markerValue = await File.ReadAllTextAsync(markerPath);
                await AddPreservationProbeAsync(initial.GetDatabasePath(), "recover-after-restart");
                var originalHash = await FileHashAsync(initial.GetDatabasePath());
                await CreateNewerSeedAsync(Path.Combine("Fixtures", LeagueOneDatabase.SeedDatabaseFileName), updatedSeed,
                    "2026-06-01T00:00:00+00:00");
                Task<Stream> OpenUpdatedPackage(string path) => path == "cache_manifest.txt"
                    ? Task.FromResult<Stream>(new MemoryStream())
                    : Task.FromResult<Stream>(File.OpenRead(updatedSeed));
                var destructiveReplaceOperations = ReplacementFileOperations.Default with
                {
                    ReplaceDatabase = (source, destination) =>
                    {
                        File.Delete(destination);
                        throw new IOException("Simulated non-atomic replace interruption.");
                    },
                    RestoreDatabase = (_, _) => throw new IOException("Simulated restore failure.")
                };
                var failing = new LeagueOneDatabase(root, OpenUpdatedPackage, destructiveReplaceOperations);

                var replacementError = await Assert.ThrowsAsync<IOException>(() => failing.InitializeAsync());

                Assert.Contains("backup was retained", replacementError.Message, StringComparison.OrdinalIgnoreCase);
                Assert.False(File.Exists(initial.GetDatabasePath()));
                Assert.Equal(markerValue, await File.ReadAllTextAsync(markerPath));
                var backupPath = Assert.Single(Directory.EnumerateFiles(root, "leagueone.db.backup-*.db"));
                Assert.Equal(originalHash, await FileHashAsync(backupPath));
                Assert.True(await BackupContainsProbeAsync(backupPath, "recover-after-restart"));

                var recovered = new LeagueOneDatabase(root, OpenFixturePackage);
                await recovered.InitializeAsync();
                Assert.Equal(originalHash, await FileHashAsync(recovered.GetDatabasePath()));
                Assert.True(await BackupContainsProbeAsync(recovered.GetDatabasePath(), "recover-after-restart"));
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
                if (File.Exists(updatedSeed)) File.Delete(updatedSeed);
            }
        }

        [Fact]
        public async Task Backup_restore_uses_creation_timestamp_when_file_mtimes_are_reversed()
        {
            var root = Path.Combine(Path.GetTempPath(), "leagueone-backup-order-" + Guid.NewGuid().ToString("N"));
            var firstSeed = Path.Combine(Path.GetTempPath(), "leagueone-order-one-" + Guid.NewGuid().ToString("N") + ".db");
            var secondSeed = Path.Combine(Path.GetTempPath(), "leagueone-order-two-" + Guid.NewGuid().ToString("N") + ".db");
            var packageSeed = Path.Combine("Fixtures", LeagueOneDatabase.SeedDatabaseFileName);
            var activeSeed = packageSeed;
            try
            {
                Task<Stream> OpenPackage(string path) => path == "cache_manifest.txt"
                    ? Task.FromResult<Stream>(new MemoryStream())
                    : Task.FromResult<Stream>(File.OpenRead(activeSeed));
                await new LeagueOneDatabase(root, OpenPackage).InitializeAsync();
                await AddPreservationProbeAsync(Path.Combine(root, LeagueOneDatabase.DatabaseFileName), "original-generation");
                await CreateNewerSeedAsync(packageSeed, firstSeed, "2026-06-01T00:00:00+00:00");
                activeSeed = firstSeed;
                await new LeagueOneDatabase(root, OpenPackage).InitializeAsync();
                await AddPreservationProbeAsync(Path.Combine(root, LeagueOneDatabase.DatabaseFileName), "first-updated-generation");
                await CreateNewerSeedAsync(firstSeed, secondSeed, "2026-07-01T00:00:00+00:00");
                activeSeed = secondSeed;
                await new LeagueOneDatabase(root, OpenPackage).InitializeAsync();

                var backups = Directory.EnumerateFiles(root, "leagueone.db.backup-*.db").ToArray();
                var backupContents = await Task.WhenAll(backups.Select(async path => (Path: path,
                    IsLatestGeneration: await BackupContainsProbeAsync(path, "first-updated-generation"))));
                var intendedLatest = Assert.Single(backupContents, item => item.IsLatestGeneration).Path;
                var older = Assert.Single(backupContents, item => !item.IsLatestGeneration).Path;
                File.SetLastWriteTimeUtc(intendedLatest, DateTime.UtcNow.AddDays(-2));
                File.SetLastWriteTimeUtc(older, DateTime.UtcNow.AddDays(2));
                Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
                File.Delete(Path.Combine(root, LeagueOneDatabase.DatabaseFileName));
                activeSeed = firstSeed;

                await new LeagueOneDatabase(root, OpenPackage).InitializeAsync();

                Assert.True(await BackupContainsProbeAsync(Path.Combine(root, LeagueOneDatabase.DatabaseFileName), "first-updated-generation"));
                Assert.False(await BackupContainsProbeAsync(Path.Combine(root, LeagueOneDatabase.DatabaseFileName), "original-generation"));
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
                if (File.Exists(firstSeed)) File.Delete(firstSeed);
                if (File.Exists(secondSeed)) File.Delete(secondSeed);
            }
        }

        [Fact]
        public async Task Newer_seed_replacements_keep_distinct_valid_backups()
        {
            var root = Path.Combine(Path.GetTempPath(), "leagueone-version-replacements-" + Guid.NewGuid().ToString("N"));
            var firstUpdatedSeed = Path.Combine(Path.GetTempPath(), "leagueone-seed-one-" + Guid.NewGuid().ToString("N") + ".db");
            var secondUpdatedSeed = Path.Combine(Path.GetTempPath(), "leagueone-seed-two-" + Guid.NewGuid().ToString("N") + ".db");
            var thirdUpdatedSeed = Path.Combine(Path.GetTempPath(), "leagueone-seed-three-" + Guid.NewGuid().ToString("N") + ".db");
            var packageSeed = Path.Combine("Fixtures", LeagueOneDatabase.SeedDatabaseFileName);
            var activeSeed = packageSeed;
            try
            {
                Task<Stream> OpenPackage(string path) => path == "cache_manifest.txt"
                    ? Task.FromResult<Stream>(new MemoryStream())
                    : Task.FromResult<Stream>(File.OpenRead(activeSeed));
                await new LeagueOneDatabase(root, OpenPackage).InitializeAsync();
                await AddPreservationProbeAsync(Path.Combine(root, LeagueOneDatabase.DatabaseFileName), "original-generation");
                await using (var pooledReader = new Microsoft.Data.Sqlite.SqliteConnection(
                    $"Data Source={Path.Combine(root, LeagueOneDatabase.DatabaseFileName)}"))
                {
                    await pooledReader.OpenAsync();
                    await using var command = pooledReader.CreateCommand();
                    command.CommandText = "PRAGMA journal_mode";
                    Assert.Equal("delete", (await command.ExecuteScalarAsync())?.ToString());
                    command.CommandText = "SELECT value FROM app_settings WHERE key='last_full_build_at'";
                    Assert.Equal("2026-05-30T03:00:35.726336+00:00", await command.ExecuteScalarAsync());
                }
                await CreateNewerSeedAsync(packageSeed, firstUpdatedSeed, "2026-06-01T00:00:00+00:00");
                activeSeed = firstUpdatedSeed;
                await new LeagueOneDatabase(root, OpenPackage).InitializeAsync();
                var afterFirstReplacement = Assert.Single(Directory.EnumerateFiles(root, "leagueone.db.backup-*.db"));
                Assert.True(await BackupContainsProbeAsync(afterFirstReplacement, "original-generation"));

                await CreateNewerSeedAsync(firstUpdatedSeed, secondUpdatedSeed, "2026-07-01T00:00:00+00:00");
                await AddPreservationProbeAsync(Path.Combine(root, LeagueOneDatabase.DatabaseFileName), "first-updated-generation");
                activeSeed = secondUpdatedSeed;
                await new LeagueOneDatabase(root, OpenPackage).InitializeAsync();

                var backups = Directory.EnumerateFiles(root, "leagueone.db.backup-*.db").ToArray();
                Assert.Equal(2, backups.Length);
                Assert.Equal(2, backups.Select(Path.GetFileName).Distinct(StringComparer.Ordinal).Count());
                var originalGenerationMatches = await Task.WhenAll(backups.Select(path => BackupContainsProbeAsync(path, "original-generation")));
                var firstGenerationMatches = await Task.WhenAll(backups.Select(path => BackupContainsProbeAsync(path, "first-updated-generation")));
                Assert.Contains(true, originalGenerationMatches);
                Assert.Contains(true, firstGenerationMatches);
                await CreateNewerSeedAsync(secondUpdatedSeed, thirdUpdatedSeed, "2026-08-01T00:00:00+00:00");
                await AddPreservationProbeAsync(Path.Combine(root, LeagueOneDatabase.DatabaseFileName), "second-updated-generation");
                activeSeed = thirdUpdatedSeed;
                await new LeagueOneDatabase(root, OpenPackage).InitializeAsync();
                backups = Directory.EnumerateFiles(root, "leagueone.db.backup-*.db").ToArray();
                Assert.Equal(2, backups.Length);
                Assert.Contains(true, await Task.WhenAll(backups.Select(path => BackupContainsProbeAsync(path, "first-updated-generation"))));
                Assert.Contains(true, await Task.WhenAll(backups.Select(path => BackupContainsProbeAsync(path, "second-updated-generation"))));
                await new LeagueOneDatabase(root, OpenPackage).InitializeAsync();
                await using var currentReader = new Microsoft.Data.Sqlite.SqliteConnection(
                    $"Data Source={Path.Combine(root, LeagueOneDatabase.DatabaseFileName)}");
                await currentReader.OpenAsync();
                await using var currentCommand = currentReader.CreateCommand();
                currentCommand.CommandText = "SELECT value FROM app_settings WHERE key='last_full_build_at'";
                Assert.Equal("2026-08-01T00:00:00+00:00", await currentCommand.ExecuteScalarAsync());
                Assert.False(File.Exists(Path.Combine(root, "leagueone.db-wal")));
                Assert.False(File.Exists(Path.Combine(root, "leagueone.db-shm")));
            }
            finally
            {
                DeleteOwnedDatabaseRoot(root);
                if (File.Exists(firstUpdatedSeed)) File.Delete(firstUpdatedSeed);
                if (File.Exists(secondUpdatedSeed)) File.Delete(secondUpdatedSeed);
                if (File.Exists(thirdUpdatedSeed)) File.Delete(thirdUpdatedSeed);
            }
        }

        private static Task<Stream> OpenFixturePackage(string path) => Task.FromResult<Stream>(path == "cache_manifest.txt"
            ? new MemoryStream()
            : File.OpenRead(Path.Combine("Fixtures", path)));

        private static async Task AddPreservationProbeAsync(string databasePath, string value)
        {
            await using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={databasePath};Pooling=False");
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = "CREATE TABLE IF NOT EXISTS preservation_probe(value TEXT NOT NULL); INSERT INTO preservation_probe VALUES ($value);";
            command.Parameters.AddWithValue("$value", value);
            await command.ExecuteNonQueryAsync();
        }

        private static async Task<bool> BackupContainsProbeAsync(string databasePath, string value)
        {
            await using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={databasePath};Mode=ReadOnly;Pooling=False");
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT EXISTS(SELECT 1 FROM preservation_probe WHERE value = $value)";
            command.Parameters.AddWithValue("$value", value);
            return Convert.ToInt64(await command.ExecuteScalarAsync()) == 1;
        }

        private static async Task<string> FileHashAsync(string path)
            => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(await File.ReadAllBytesAsync(path)));

        private static async Task CreateNewerSeedAsync(string sourcePath, string destinationPath, string generatedAt)
        {
            File.Copy(sourcePath, destinationPath);
            File.SetAttributes(destinationPath, FileAttributes.Normal);
            await using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={destinationPath};Pooling=False");
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = "UPDATE app_settings SET value = $value WHERE key = 'last_full_build_at'";
            command.Parameters.AddWithValue("$value", generatedAt);
            Assert.Equal(1, await command.ExecuteNonQueryAsync());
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
