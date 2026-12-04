using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Threading;
using OneRugbyNavi2.Infrastructure;

namespace OneRugbyNavi2
{
    public sealed class ScheduleCacheData
    {
        public int CacheVersion { get; init; }
        public DateTimeOffset SavedAt { get; init; }
        public bool IsPartial { get; init; }
        public string SeasonLabel { get; init; } = "";
        public string SeasonKey { get; init; } = "";
        public DateTimeOffset? LastAttemptAt { get; init; }
        public DateTimeOffset? LastSuccessAt { get; init; }
        public string? CacheReadWarning { get; init; }
        public IReadOnlyDictionary<string, ScheduleCategorySnapshot> SyncStatuses { get; init; } = new Dictionary<string, ScheduleCategorySnapshot>();
        public List<ScheduleFetcher.Item> Div1 { get; init; } = new();
        public List<ScheduleFetcher.Item> Div2 { get; init; } = new();
        public List<ScheduleFetcher.Item> Div3 { get; init; } = new();
        public List<ScheduleFetcher.Item> Replacement { get; init; } = new();
        public List<ScheduleFetcher.Item> Other { get; init; } = new();

        public DateTimeOffset LastUpdated => SavedAt;
    }

    public enum ScheduleCacheLoadStatus
    {
        Available,
        LegacyFallback,
        NotFound,
        CorruptData,
        UnsupportedSchema,
        StorageError
    }

    public sealed record ScheduleCacheLoadResult(ScheduleCacheData? Data, ScheduleCacheLoadStatus Status, string? Detail = null);

    internal sealed class ScheduleCachePayload
    {
        public int CacheVersion { get; set; }
        public DateTimeOffset SavedAt { get; set; }
        public bool IsPartial { get; set; }
        public string SeasonLabel { get; set; } = "";
        public string SeasonKey { get; set; } = "";
        public List<ScheduleFetcher.Item> Div1 { get; set; } = new();
        public List<ScheduleFetcher.Item> Div2 { get; set; } = new();
        public List<ScheduleFetcher.Item> Div3 { get; set; } = new();
        public List<ScheduleFetcher.Item> Replacement { get; set; } = new();
        public List<ScheduleFetcher.Item> Other { get; set; } = new();
    }

    public static class ScheduleCacheStore
    {
        private const int CurrentCacheVersion = 3;
        private const long MaximumLegacyCacheBytes = 24L * 1024 * 1024;
        private static readonly string[] CategoryCodes = { "D1", "D2", "D3", "Replacement", "Other" };
        private static readonly SemaphoreSlim MigrationGate = new(1, 1);
        internal static Action<string> LegacyFileDeleteForTests { get; set; } = File.Delete;
        private static ScheduleSqliteRepository? _repository;
        private static string? _appDataDirectory;
        private static string AppDataDirectory => Volatile.Read(ref _appDataDirectory) ??
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OneRugbyNavi2");
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = false
        };

        private static ScheduleSqliteRepository Repository => _repository ??= new ScheduleSqliteRepository(
            Path.Combine(AppDataDirectory, "schedule-user-v1.db"));

        public static Task InitializeAsync(CancellationToken cancellationToken = default) => Repository.InitializeAsync(cancellationToken);

        public static void Configure(ScheduleSqliteRepository repository, string appDataDirectory)
        {
            ArgumentNullException.ThrowIfNull(repository);
            ArgumentException.ThrowIfNullOrWhiteSpace(appDataDirectory);
            var normalizedPath = Path.GetFullPath(appDataDirectory);
            var configuredPath = Interlocked.CompareExchange(ref _appDataDirectory, normalizedPath, null);
            if (configuredPath is not null && !string.Equals(configuredPath, normalizedPath, StringComparison.Ordinal))
                throw new InvalidOperationException("Schedule cache storage has already been configured with a different app data directory.");
            var existingRepository = Interlocked.CompareExchange(ref _repository, repository, null);
            if (existingRepository is not null && !string.Equals(existingRepository.DatabasePath, repository.DatabasePath, StringComparison.Ordinal))
                throw new InvalidOperationException("Schedule cache has already been configured with a different SQLite repository.");
        }

        public static Task SaveAsync(
            IReadOnlyCollection<ScheduleFetcher.Item> div1,
            IReadOnlyCollection<ScheduleFetcher.Item> div2,
            IReadOnlyCollection<ScheduleFetcher.Item> div3,
            DateTimeOffset lastUpdated)
        {
            var seasonKey = div1.Concat(div2).Concat(div3).FirstOrDefault()?.SeasonKey ?? "";
            var seasonLabel = div1.Concat(div2).Concat(div3).FirstOrDefault()?.SeasonLabel ?? "";
            return SaveAsync(seasonKey, seasonLabel, div1, div2, div3, Array.Empty<ScheduleFetcher.Item>(), Array.Empty<ScheduleFetcher.Item>(), lastUpdated);
        }

        public static async Task SaveAsync(
            string seasonKey,
            string seasonLabel,
            IReadOnlyCollection<ScheduleFetcher.Item> div1,
            IReadOnlyCollection<ScheduleFetcher.Item> div2,
            IReadOnlyCollection<ScheduleFetcher.Item> div3,
            IReadOnlyCollection<ScheduleFetcher.Item> replacement,
            IReadOnlyCollection<ScheduleFetcher.Item> other,
            DateTimeOffset savedAt,
            bool isPartial = false,
            IReadOnlyDictionary<string, string?>? categoryErrors = null,
            CancellationToken cancellationToken = default)
        {
            ValidateSeasonIdentity(seasonKey, seasonLabel);
            var categories = new[]
            {
                MakeWrite("D1", div1), MakeWrite("D2", div2), MakeWrite("D3", div3),
                MakeWrite("Replacement", replacement), MakeWrite("Other", other)
            };
            await Repository.CommitFetchAsync(seasonKey, seasonLabel, categories, DateTimeOffset.UtcNow, savedAt, cancellationToken);

            ScheduleCategoryWrite MakeWrite(string code, IReadOnlyCollection<ScheduleFetcher.Item> items)
            {
                var error = categoryErrors is not null && categoryErrors.TryGetValue(code, out var value) ? value : null;
                var payload = JsonSerializer.Serialize(items, JsonOptions);
                return new ScheduleCategoryWrite(code, payload, items.Count, error is null, error, error is not null || (isPartial && categoryErrors is null));
            }
        }

        public static Task<ScheduleCacheData?> LoadAsync() => LoadLatestAsync();

        public static async Task<ScheduleCacheData?> LoadAsync(string seasonKey, string seasonLabel)
            => (await LoadWithStatusAsync(seasonKey, seasonLabel)).Data;

        public static async Task<ScheduleCacheLoadResult> LoadWithStatusAsync(string seasonKey, string seasonLabel)
        {
            ValidateSeasonIdentity(seasonKey, seasonLabel, requireLabel: false);
            await ImportLegacySeasonAsync(seasonKey);
            Exception? databaseFailure = null;
            try
            {
                var snapshot = await Repository.LoadSeasonAsync(seasonKey);
                if (snapshot is not null && TryMapSnapshot(snapshot, out var current))
                {
                    var issue = snapshot.Categories.Values.Select(row => row.ValidationIssue).FirstOrDefault(value => value.HasValue);
                    if (issue.HasValue)
                        return new ScheduleCacheLoadResult(current,
                            issue == ScheduleCategoryValidationIssue.UnsupportedDataVersion
                                ? ScheduleCacheLoadStatus.UnsupportedSchema
                                : ScheduleCacheLoadStatus.CorruptData,
                            current.CacheReadWarning);
                    if (current.CacheReadWarning is not null)
                        return new ScheduleCacheLoadResult(current, ScheduleCacheLoadStatus.CorruptData, current.CacheReadWarning);
                    return new ScheduleCacheLoadResult(current, ScheduleCacheLoadStatus.Available);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or JsonException or Microsoft.Data.Sqlite.SqliteException)
            {
                databaseFailure = ex;
            }

            var legacy = await FindLegacySeasonWithStatusAsync(seasonKey, seasonLabel);
            if (legacy.Data is not null && TryMapLegacy(legacy.Data, out var result))
                return new ScheduleCacheLoadResult(result, ScheduleCacheLoadStatus.LegacyFallback,
                    databaseFailure is null ? null : "The SQLite schedule cache could not be read; using the legacy cache.");
            if (legacy.Status is ScheduleCacheLoadStatus.CorruptData or ScheduleCacheLoadStatus.UnsupportedSchema or ScheduleCacheLoadStatus.StorageError)
                return legacy;
            if (databaseFailure is not null)
                return new ScheduleCacheLoadResult(null, ScheduleCacheLoadStatus.StorageError, "The SQLite schedule cache could not be read.");
            return new ScheduleCacheLoadResult(null, ScheduleCacheLoadStatus.NotFound);
        }

        public static async Task<ScheduleCacheData?> LoadLatestAsync()
        {
            var seasonKey = SeasonCatalog.CurrentSeasonKey;
            return await LoadAsync(seasonKey, SeasonCatalog.ToSeasonLabel(seasonKey));
        }

        private static async Task<ScheduleCacheData?> LoadPathAsync(string path)
            => (await LoadLegacyPathWithStatusAsync(path)).Data;

        private static async Task<ScheduleCacheLoadResult> LoadLegacyPathWithStatusAsync(string path)
        {
            try
            {
                if (!File.Exists(path)) return new ScheduleCacheLoadResult(null, ScheduleCacheLoadStatus.NotFound);
                if (new FileInfo(path).Length > MaximumLegacyCacheBytes)
                    return new ScheduleCacheLoadResult(null, ScheduleCacheLoadStatus.CorruptData, "Legacy schedule cache exceeds the size limit.");
                var json = await File.ReadAllTextAsync(path);
                var payload = JsonSerializer.Deserialize<ScheduleCachePayload>(json, JsonOptions);
                if (payload is null || string.IsNullOrWhiteSpace(payload.SeasonKey) || string.IsNullOrWhiteSpace(payload.SeasonLabel))
                    return new ScheduleCacheLoadResult(null, ScheduleCacheLoadStatus.CorruptData, "Legacy schedule cache has an invalid document.");
                if (payload.CacheVersion != CurrentCacheVersion)
                    return new ScheduleCacheLoadResult(null, ScheduleCacheLoadStatus.UnsupportedSchema, "Legacy schedule cache uses an unsupported version.");

                var div1 = ScheduleFetcher.NormalizeCachedMatches(payload.Div1 ?? new List<ScheduleFetcher.Item>());
                var div2 = ScheduleFetcher.NormalizeCachedMatches(payload.Div2 ?? new List<ScheduleFetcher.Item>());
                var div3 = ScheduleFetcher.NormalizeCachedMatches(payload.Div3 ?? new List<ScheduleFetcher.Item>());
                var replacement = payload.Replacement ?? new List<ScheduleFetcher.Item>();
                var other = payload.Other ?? new List<ScheduleFetcher.Item>();

                if (HasInvalidTeamCache(div1) ||
                    HasInvalidTeamCache(div2) ||
                    HasInvalidTeamCache(div3) ||
                    HasInvalidTeamCache(replacement) ||
                    HasInvalidTeamCache(other))
                {
                    return new ScheduleCacheLoadResult(null, ScheduleCacheLoadStatus.CorruptData, "Legacy schedule cache contains invalid team rows.");
                }

                return new ScheduleCacheLoadResult(new ScheduleCacheData
                {
                    CacheVersion = payload.CacheVersion,
                    SavedAt = payload.SavedAt,
                    IsPartial = payload.IsPartial,
                    SeasonKey = payload.SeasonKey,
                    SeasonLabel = payload.SeasonLabel,
                    Div1 = div1,
                    Div2 = div2,
                    Div3 = div3,
                    Replacement = replacement,
                    Other = other
                }, ScheduleCacheLoadStatus.Available);
            }
            catch (JsonException)
            {
                return new ScheduleCacheLoadResult(null, ScheduleCacheLoadStatus.CorruptData, "Legacy schedule cache is not valid JSON.");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            { return new ScheduleCacheLoadResult(null, ScheduleCacheLoadStatus.StorageError, "Legacy schedule cache could not be read."); }
        }

        public static async Task<bool> DeleteAsync()
        {
            await MigrationGate.WaitAsync();
            try
            {
                var legacyPaths = Directory.Exists(AppDataDirectory)
                    ? Directory.EnumerateFiles(AppDataDirectory, "schedule-cache-*.json").ToArray()
                    : Array.Empty<string>();
                // Remove import candidates first. If filesystem deletion fails, retain the
                // complete SQLite cache instead of allowing a later load to resurrect it.
                foreach (var file in legacyPaths)
                {
                    LegacyFileDeleteForTests(file);
                }

                await Repository.DeleteAllAsync();
                return true;
            }
            catch
            {
                return false;
            }
            finally { MigrationGate.Release(); }
        }

        private static void ValidateSeasonIdentity(string seasonKey, string seasonLabel, bool requireLabel = true)
        {
            if (seasonKey is null || !Regex.IsMatch(seasonKey, @"^\d{4}$", RegexOptions.CultureInvariant))
                throw new ArgumentException("Season key must be a four-digit start year.", nameof(seasonKey));
            if (requireLabel && string.IsNullOrWhiteSpace(seasonLabel))
                throw new ArgumentException("Season label is required.", nameof(seasonLabel));
        }

        private static async Task ImportLegacySeasonAsync(string seasonKey)
        {
            await MigrationGate.WaitAsync();
            try
            {
                if (!Directory.Exists(AppDataDirectory)) return;
                foreach (var path in Directory.EnumerateFiles(AppDataDirectory, "schedule-cache-*.json"))
                {
                    var data = await LoadPathAsync(path);
                    if (data is null || !string.Equals(data.SeasonKey, seasonKey, StringComparison.Ordinal)) continue;
                    var rows = new[]
                    {
                        LegacyWrite("D1", data.Div1), LegacyWrite("D2", data.Div2), LegacyWrite("D3", data.Div3),
                        LegacyWrite("Replacement", data.Replacement), LegacyWrite("Other", data.Other)
                    };
                    await Repository.ImportLegacyAsync(data.SeasonKey, data.SeasonLabel, rows, data.SavedAt, data.IsPartial);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or JsonException or Microsoft.Data.Sqlite.SqliteException) { }
            finally { MigrationGate.Release(); }
        }

        private static async Task<ScheduleCacheLoadResult> FindLegacySeasonWithStatusAsync(string seasonKey, string seasonLabel)
        {
            try
            {
                if (!Directory.Exists(AppDataDirectory)) return new ScheduleCacheLoadResult(null, ScheduleCacheLoadStatus.NotFound);
                ScheduleCacheLoadResult? expectedPathFailure = null;
                var expectedPath = GetCachePath(seasonKey, seasonLabel);
                foreach (var path in Directory.EnumerateFiles(AppDataDirectory, "schedule-cache-*.json"))
                {
                    var candidate = await LoadLegacyPathWithStatusAsync(path);
                    if (candidate.Data is not null && string.Equals(candidate.Data.SeasonKey, seasonKey, StringComparison.Ordinal))
                        return new ScheduleCacheLoadResult(candidate.Data, ScheduleCacheLoadStatus.LegacyFallback);
                    if (string.Equals(path, expectedPath, StringComparison.Ordinal) && candidate.Status is not ScheduleCacheLoadStatus.NotFound)
                        expectedPathFailure = candidate;
                }
                return expectedPathFailure ?? new ScheduleCacheLoadResult(null, ScheduleCacheLoadStatus.NotFound);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            { return new ScheduleCacheLoadResult(null, ScheduleCacheLoadStatus.StorageError, "Legacy schedule cache files could not be listed."); }
        }

        private static ScheduleCategoryWrite LegacyWrite(string category, IReadOnlyCollection<ScheduleFetcher.Item> items)
            => new(category, JsonSerializer.Serialize(items, JsonOptions), items.Count, true);

        private static bool TryMapSnapshot(ScheduleSeasonSnapshot snapshot, out ScheduleCacheData data)
        {
            var lists = new Dictionary<string, List<ScheduleFetcher.Item>>(StringComparer.Ordinal);
            var issues = new List<string>();
            foreach (var category in CategoryCodes)
            {
                if (!snapshot.Categories.TryGetValue(category, out var row))
                {
                    lists[category] = new List<ScheduleFetcher.Item>();
                    issues.Add($"{category}: no saved snapshot");
                    continue;
                }

                if (row.ValidationIssue.HasValue)
                {
                    lists[category] = new List<ScheduleFetcher.Item>();
                    issues.Add($"{category}: {row.ValidationIssue}");
                    continue;
                }

                try
                {
                    var items = JsonSerializer.Deserialize<List<ScheduleFetcher.Item>>(row.PayloadJson, JsonOptions) ?? new();
                    if (items.Count != row.ItemCount || HasInvalidTeamCache(items))
                        throw new InvalidDataException("Stored schedule category failed validation.");
                    lists[category] = ScheduleFetcher.NormalizeCachedMatches(items);
                }
                catch (Exception ex) when (ex is JsonException or InvalidDataException)
                {
                    lists[category] = new List<ScheduleFetcher.Item>();
                    issues.Add($"{category}: {ex.Message}");
                }
            }

            data = new ScheduleCacheData
            {
                CacheVersion = CurrentCacheVersion, SavedAt = snapshot.LastSuccessAtUtc ?? DateTimeOffset.MinValue,
                IsPartial = snapshot.IsPartial, SeasonKey = snapshot.SeasonKey, SeasonLabel = snapshot.SeasonLabel,
                SyncStatuses = snapshot.Categories,
                LastAttemptAt = snapshot.Categories.Values.Where(row => row.LastAttemptAtUtc.HasValue).Select(row => row.LastAttemptAtUtc).Max(),
                LastSuccessAt = snapshot.LastSuccessAtUtc,
                CacheReadWarning = issues.Count == 0 ? null : string.Join("; ", issues),
                Div1 = lists["D1"], Div2 = lists["D2"], Div3 = lists["D3"],
                Replacement = lists["Replacement"], Other = lists["Other"]
            };
            return true;
        }

        private static bool TryMapLegacy(ScheduleCacheData legacy, out ScheduleCacheData data)
        {
            if (legacy.CacheVersion == CurrentCacheVersion && !HasInvalidTeamCache(legacy.Div1.Concat(legacy.Div2).Concat(legacy.Div3).Concat(legacy.Replacement).Concat(legacy.Other)))
            {
                data = legacy;
                return true;
            }
            data = null!;
            return false;
        }

        public static string GetCachePath(string seasonKey, string seasonLabel)
        {
            var token = !string.IsNullOrWhiteSpace(seasonLabel)
                ? seasonLabel.Replace("シーズン", "", StringComparison.Ordinal)
                : seasonKey;
            return Path.Combine(AppDataDirectory, $"schedule-cache-{SafeFileToken(token)}.json");
        }

        private static string SafeFileToken(string value)
        {
            var normalized = value
                .Replace("ｰ", "-", StringComparison.Ordinal)
                .Replace("－", "-", StringComparison.Ordinal)
                .Replace("ー", "-", StringComparison.Ordinal);
            normalized = Regex.Replace(normalized, @"[^0-9A-Za-z_\-]", "");
            return string.IsNullOrWhiteSpace(normalized) ? "latest" : normalized;
        }

        private static bool HasInvalidTeamCache(IEnumerable<ScheduleFetcher.Item>? items)
        {
            if (items == null)
            {
                return false;
            }

            foreach (var item in items)
            {
                if (LooksLikeMatchCard(item.Home) || LooksLikeMatchCard(item.Away))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool LooksLikeMatchCard(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            return Regex.IsMatch(
                value,
                @"(?<![A-Za-z])(?:v|V|vs|VS|Ｖ|ｖ)(?![A-Za-z])");
        }
    }
}
