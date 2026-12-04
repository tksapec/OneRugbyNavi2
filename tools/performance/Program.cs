using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;
using OneRugbyNavi2;
using OneRugbyNavi2.Infrastructure;

const int Warmups = 3;
const int Repetitions = 10;
var repositoryRoot = FindRepositoryRoot();
using var temporaryDirectories = new TemporaryDirectoryRegistry();
SQLitePCL.Batteries.Init();
if (args.Contains("--verify-temp-cleanup", StringComparer.Ordinal))
{
    VerifyTemporaryDirectoryCleanup();
    return;
}
if (args.Contains("--verify-measurement-consistency", StringComparer.Ordinal))
{
    VerifyMeasurementConsistency();
    return;
}
var manifestPath = GetArg(args, "--revision11-manifest") ?? Path.Combine(repositoryRoot, "player-data", "manifest.json");
var outputPath = Path.GetFullPath(GetArg(args, "--output") ?? Path.Combine(repositoryRoot, "artifacts", "performance-batch-11.json"));
if (!File.Exists(manifestPath)) throw new FileNotFoundException("Revision 11 manifest is required; pass --revision11-manifest.", manifestPath);

var results = new List<Measurement>();
var fixturePath = Path.Combine(repositoryRoot, "Resources", "Raw", "league-one-players-2026-27.json");
var fixtureJson = await File.ReadAllTextAsync(fixturePath);
if (!PlayerCatalogParser.TryParse(fixtureJson, out var catalog, out var parseErrors))
    throw new InvalidDataException(string.Join(Environment.NewLine, parseErrors));
var largeCatalog = Enumerable.Range(0, 10).SelectMany(_ => catalog.Players).ToArray();
var indexed = PlayerSearch.CreateIndex(catalog.Players);
var largeIndex = PlayerSearch.CreateIndex(largeCatalog);

await Measure("search.index_build.1446", Warmups, Repetitions, _ =>
{
    var result = PlayerSearch.CreateIndex(catalog.Players);
    if (PlayerSearch.Search(result, null).Count != catalog.Players.Count) throw new InvalidDataException("Search index lost rows.");
    return Task.FromResult<SampleExtra?>(new SampleExtra(0, catalog.Players.Count, "validated index records"));
});
await Measure("search.query_rebuild.1446", Warmups, Repetitions, _ =>
{
    var result = PlayerSearch.Search(catalog.Players, "静岡");
    if (result.Count != 67) throw new InvalidDataException($"Unexpected search count: {result.Count}");
    return Task.FromResult<SampleExtra?>(new SampleExtra(0, result.Count, "query=静岡"));
});
await Measure("search.query_reuse.1446", Warmups, Repetitions, _ =>
{
    var result = PlayerSearch.Search(indexed, "静岡");
    if (result.Count != 67) throw new InvalidDataException($"Unexpected search count: {result.Count}");
    return Task.FromResult<SampleExtra?>(new SampleExtra(0, result.Count, "query=静岡"));
});
await Measure("search.index_build.14460", Warmups, Repetitions, _ =>
{
    var result = PlayerSearch.CreateIndex(largeCatalog);
    if (PlayerSearch.Search(result, null).Count != largeCatalog.Length) throw new InvalidDataException("Synthetic search index lost rows.");
    return Task.FromResult<SampleExtra?>(new SampleExtra(0, largeCatalog.Length, "validated index records"));
});
await Measure("search.query_reuse.14460", Warmups, Repetitions, _ =>
{
    var result = PlayerSearch.Search(largeIndex, "静岡");
    if (result.Count != 670) throw new InvalidDataException($"Unexpected synthetic search count: {result.Count}");
    return Task.FromResult<SampleExtra?>(new SampleExtra(0, result.Count, "query=静岡"));
});

foreach (var fixtureCount in new[] { 0, 100, 1000 })
{
    await Measure($"sqlite.initialize.empty.{fixtureCount}", Warmups, Repetitions, async iteration =>
    {
        var path = TempDb(iteration, "empty", fixtureCount);
        var repo = new ScheduleSqliteRepository(path);
        await repo.InitializeAsync();
        if (!File.Exists(path)) throw new InvalidDataException("SQLite initialization did not create the database.");
        return new SampleExtra(new FileInfo(path).Length, 0, "schema-init");
    });

    var fixturePayload = JsonSerializer.Serialize(Enumerable.Range(0, fixtureCount).Select(i => new
    {
        matchId = $"synthetic-{fixtureCount}-{i}", home = $"Home {i % 30}", away = $"Away {i % 30}", date = $"2027-01-{i % 28 + 1:00}", kickoff = "14:00", status = "予定"
    }).ToArray());
    await Measure($"sqlite.snapshot.save.{fixtureCount}", Warmups, Repetitions, async iteration =>
    {
        var path = TempDb(iteration, "save", fixtureCount);
        var repo = new ScheduleSqliteRepository(path);
        await repo.InitializeAsync();
        var allocatedBefore = GC.GetTotalAllocatedBytes(true);
        var startSave = Stopwatch.GetTimestamp();
        await repo.CommitFetchAsync("2026", "2026-27", [new ScheduleCategoryWrite("D1", fixturePayload, fixtureCount, true)], DateTimeOffset.UtcNow);
        var saveMs = Stopwatch.GetElapsedTime(startSave).TotalMilliseconds;
        var saveAllocated = GC.GetTotalAllocatedBytes(true) - allocatedBefore;
        var saved = await repo.LoadSeasonAsync("2026");
        if (saved?.Categories["D1"].ItemCount != fixtureCount) throw new InvalidDataException("SQLite snapshot count mismatch.");
        return new SampleExtra(DatabaseBytes(path), fixtureCount, "write+read-check", saveMs, saveAllocated);
    });
}

// Use synthetic legacy JSON records in an isolated temporary app-data directory. One static repository is configured once;
// each repetition imports a different season, exercising the production ScheduleCacheStore migration path.
var migrationRoot = temporaryDirectories.Create("onerugbynavi2-b12-migration-");
var migrationRepository = new ScheduleSqliteRepository(Path.Combine(migrationRoot, "schedule-user-v1.db"));
ScheduleCacheStore.Configure(migrationRepository, migrationRoot);
await migrationRepository.InitializeAsync();
var attendanceTimestamp = DateTimeOffset.UtcNow;
var attendancePlanKey = AttendancePlanIdentity.Create("2026", "D1", "synthetic-attendance", null, "12月2日", "14:00", "Home", "Away");
await migrationRepository.SaveAttendancePlanAsync(new AttendancePlan(
    attendancePlanKey, "2026", "2026-27", "D1", "synthetic-attendance", "", "Home", "Away", "12月2日", "14:00", "Venue", "予定",
    null, null, null, null, null, "Section A", "private note", true, false, attendanceTimestamp, attendanceTimestamp));
var migrationSeasonSequence = 0;
foreach (var count in new[] { 100, 1000 })
{
    var payload = JsonSerializer.Serialize(new
    {
        CacheVersion = 3, SavedAt = DateTimeOffset.UtcNow, IsPartial = false, SeasonLabel = "synthetic", SeasonKey = "2026",
        Div1 = Enumerable.Range(0, count).Select(i => LegacyMatch("2026", i)).ToArray(), Div2 = Array.Empty<object>(), Div3 = Array.Empty<object>()
    });
    await Measure($"sqlite.legacy_json_migration.{count}", Warmups, Repetitions, async iteration =>
    {
        var season = (2000 + migrationSeasonSequence++).ToString();
        var rowData = JsonSerializer.Serialize(new
        {
            CacheVersion = 3, SavedAt = DateTimeOffset.UtcNow, IsPartial = false, SeasonLabel = $"synthetic {season}", SeasonKey = season,
            Div1 = Enumerable.Range(0, count).Select(i => LegacyMatch(season, i)).ToArray(), Div2 = Array.Empty<object>(), Div3 = Array.Empty<object>()
        });
        var legacyPath = Path.Combine(migrationRoot, $"schedule-cache-{season}.json");
        await File.WriteAllTextAsync(legacyPath, rowData);
        var databaseBytesBefore = DatabaseBytes(migrationRepository.DatabasePath);
        var beforeAlloc = GC.GetTotalAllocatedBytes(true);
        var before = Stopwatch.GetTimestamp();
        var loaded = await ScheduleCacheStore.LoadWithStatusAsync(season, $"synthetic {season}");
        var elapsed = Stopwatch.GetElapsedTime(before).TotalMilliseconds;
        var allocated = GC.GetTotalAllocatedBytes(true) - beforeAlloc;
        if (loaded.Data?.Div1.Count != count) throw new InvalidDataException($"Legacy JSON migration lost rows: status={loaded.Status}; count={loaded.Data?.Div1.Count}; season={season}; detail={loaded.Detail}");
        var attendancePlans = await migrationRepository.LoadAttendancePlansAsync();
        if (attendancePlans.Count != 1 || attendancePlans[0].PlanKey != attendancePlanKey || attendancePlans[0].Note != "private note")
            throw new InvalidDataException("Schedule migration changed or removed the independent attendance plan.");
        var databaseBytesAfter = DatabaseBytes(migrationRepository.DatabasePath);
        return new SampleExtra(Math.Max(0, databaseBytesAfter - databaseBytesBefore), count, $"migration-status={loaded.Status};attendance-plan-preserved=true;database-growth-bytes={Math.Max(0, databaseBytesAfter - databaseBytesBefore)}", elapsed, allocated);
    });
}

var normalizationFixtures = Enumerable.Range(0, 1000).Select(i => LegacyMatch("2026", i)).ToArray();
await Measure("sqlite.legacy_normalization.1000", Warmups, Repetitions, _ =>
{
    var normalized = ScheduleFetcher.NormalizeCachedMatches(normalizationFixtures);
    if (normalized.Count != normalizationFixtures.Length) throw new InvalidDataException("Ambiguous legacy fixtures were unexpectedly merged.");
    return Task.FromResult<SampleExtra?>(new SampleExtra(0, normalized.Count, "1000 synthetic fixtures; ambiguous duplicate groups preserved"));
});

// V2 sync is driven against the immutable revision-11 release files with an in-memory HTTP handler.
var release = await Release.LoadAsync(manifestPath);
await Measure("v2.initial_revision11", Warmups, 5, async iteration => await RunV2("initial", release, null));
await Measure("v2.no_change_revision11", Warmups, 5, async iteration => await RunV2("no-change", release, null));
await Measure("v2.one_shard_changed", Warmups, 5, async iteration => await RunV2("one-changed", release, null));
await Measure("v2.all_shards_changed", Warmups, 5, async iteration => await RunV2("all-changed", release, null));
await Measure("v2.corrupt_oversized_shard_recovery", Warmups, 5, async iteration => await RunV2("oversized", release, null));
await Measure("v2.failed_update_previous_generation", Warmups, 5, async iteration => await RunV2("failed-update", release, null));

ValidateMeasurementConsistency(results);
var json = JsonSerializer.Serialize(new
{
    schemaVersion = 1,
    measuredAtUtc = DateTimeOffset.UtcNow,
    environment = new { sdk = "11.0.100", os = System.Runtime.InteropServices.RuntimeInformation.OSDescription, architecture = System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString(), configuration = "Release", processorCount = Environment.ProcessorCount },
    methodology = new { warmups = Warmups, defaultRepetitions = Repetitions, allocatedBytes = "GC.GetTotalAllocatedBytes(true) delta / repetition; includes whole isolated harness process activity during operation", workingSetBytes = "process working set delta is not per-case; reported as process-level metadata", fixture = "bundled player catalog revision 2026-12-01 plus synthetic 10x duplicates; synthetic SQLite fixture rows; local immutable revision 11 candidate; no external network" },
    results
}, new JsonSerializerOptions { WriteIndented = true });
Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
await File.WriteAllTextAsync(outputPath, json);
var csvPath = Path.ChangeExtension(outputPath, ".csv");
await File.WriteAllTextAsync(csvPath, "case,warmups,repetitions,p50_ms,p95_ms,min_ms,max_ms,allocated_bytes_per_iteration,db_or_fixture_bytes,records,details\n" +
    string.Join('\n', results.Select(x => $"{x.Case},{x.Warmups},{x.Samples.Count},{x.P50Ms:F3},{x.P95Ms:F3},{x.MinMs:F3},{x.MaxMs:F3},{x.AllocatedBytesPerIteration:F0},{x.ExtraBytes},{x.Records},\"{x.Detail.Replace("\"", "\"\"")}\"")) + "\n");
Console.WriteLine($"Wrote measurements: {outputPath}");
Console.WriteLine($"Wrote measurements: {csvPath}");
foreach (var item in results) Console.WriteLine($"{item.Case}: p50={item.P50Ms:F3}ms p95={item.P95Ms:F3}ms min={item.MinMs:F3}ms max={item.MaxMs:F3}ms allocated={item.AllocatedBytesPerIteration:F0}B/op records={item.Records} bytes={item.ExtraBytes}");

async Task Measure(string name, int warmups, int repetitions, Func<int, Task<SampleExtra?>> operation)
{
    var samples = new List<double>();
    var allocationDeltas = new List<long>();
    long extraBytes = 0;
    var records = 0;
    var details = "";
    for (var i = 0; i < warmups + repetitions; i++)
    {
        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        var beforeAllocated = GC.GetTotalAllocatedBytes(true);
        var start = Stopwatch.GetTimestamp();
        var extra = await operation(i);
        var duration = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        var allocated = GC.GetTotalAllocatedBytes(true) - beforeAllocated;
        if (extra?.DurationMs is { } measuredDuration) duration = measuredDuration;
        if (extra?.AllocatedBytes is { } measuredAllocated) allocated = measuredAllocated;
        if (i >= warmups)
        {
            samples.Add(duration);
            allocationDeltas.Add(allocated);
            if (extra is not null && (i == warmups || extra.Bytes >= extraBytes))
            {
                extraBytes = extra.Bytes;
                records = extra.Records;
                details = extra.Detail;
            }
        }
    }
    var sorted = samples.Order().ToArray();
    results.Add(new Measurement(name, warmups, samples, Percentile(sorted, .50), Percentile(sorted, .95), sorted[0], sorted[^1], allocationDeltas.Average(), extraBytes, records, details));
}

static async Task<SampleExtra?> RunV2(string mode, Release release, int? iteration)
{
    var cache = Path.Combine(Path.GetTempPath(), "onerugbynavi2-b12-v2-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(cache);
    var handler = new ReleaseHandler(release);
    double? targetDuration = null; long? targetAllocated = null;
    using var http = new HttpClient(handler);
    var service = new PlayerCatalogDistributionService(http, cache);
    var budgetScansBefore = 0;
    var budgetReadsBefore = 0;
    long budgetBytesBefore = 0;
    var shardParsesBefore = 0;
    long shardParseBytesBefore = 0;
    long shardProcessingTicksBefore = 0;
    long shardProcessingAllocatedBefore = 0;
    try
    {
        if (mode == "initial")
        {
            var startTarget = Stopwatch.GetTimestamp();
            shardParsesBefore = service.ShardJsonParseCount; shardParseBytesBefore = service.ShardJsonParseBytes;
            shardProcessingTicksBefore = service.ShardProcessingElapsedTicks; shardProcessingAllocatedBefore = service.ShardProcessingAllocatedBytes;
            var allocatedBefore = GC.GetTotalAllocatedBytes(true);
            var updated = await service.UpdateAsync();
            var duration = Stopwatch.GetElapsedTime(startTarget).TotalMilliseconds;
            var allocated = GC.GetTotalAllocatedBytes(true) - allocatedBefore;
            VerifyCatalog(updated.Catalog, release);
            targetDuration = duration; targetAllocated = allocated;
        }
        else if (mode == "no-change")
        {
            var first = await service.UpdateAsync();
            handler.ResetCounters();
            budgetScansBefore = service.ShardCacheBudgetScans; budgetReadsBefore = service.ShardCacheBudgetEnvelopeReads; budgetBytesBefore = service.ShardCacheBudgetEnvelopeBytes;
            shardParsesBefore = service.ShardJsonParseCount; shardParseBytesBefore = service.ShardJsonParseBytes;
            shardProcessingTicksBefore = service.ShardProcessingElapsedTicks; shardProcessingAllocatedBefore = service.ShardProcessingAllocatedBytes;
            var startTarget = Stopwatch.GetTimestamp(); var allocatedBefore = GC.GetTotalAllocatedBytes(true);
            var second = await service.UpdateAsync();
            targetDuration = Stopwatch.GetElapsedTime(startTarget).TotalMilliseconds; targetAllocated = GC.GetTotalAllocatedBytes(true) - allocatedBefore;
            if (second.Changed || first.Catalog.Players.Count != second.Catalog.Players.Count) throw new InvalidDataException("No-change sync mismatch.");
        }
        else if (mode is "one-changed" or "all-changed")
        {
            var first = await service.UpdateAsync();
            var changed = await release.WithChangedShardsAsync(mode == "all-changed");
            handler.SetRelease(changed);
            handler.ResetCounters();
            budgetScansBefore = service.ShardCacheBudgetScans; budgetReadsBefore = service.ShardCacheBudgetEnvelopeReads; budgetBytesBefore = service.ShardCacheBudgetEnvelopeBytes;
            shardParsesBefore = service.ShardJsonParseCount; shardParseBytesBefore = service.ShardJsonParseBytes;
            shardProcessingTicksBefore = service.ShardProcessingElapsedTicks; shardProcessingAllocatedBefore = service.ShardProcessingAllocatedBytes;
            var startTarget = Stopwatch.GetTimestamp(); var allocatedBefore = GC.GetTotalAllocatedBytes(true);
            var second = await service.UpdateAsync();
            targetDuration = Stopwatch.GetElapsedTime(startTarget).TotalMilliseconds; targetAllocated = GC.GetTotalAllocatedBytes(true) - allocatedBefore;
            var expectedRequests = mode == "all-changed"
                ? changed.Shards.Where((shard, index) => !string.Equals(shard.Hash, release.Shards[index].Hash, StringComparison.Ordinal)).Count()
                : 1;
            if (!second.Changed || second.Catalog.Players.Count != first.Catalog.Players.Count || handler.ShardRequests != expectedRequests)
                throw new InvalidDataException($"Changed shard sync mismatch: expected {expectedRequests} shard requests, got {handler.ShardRequests}.");
        }
        else if (mode == "oversized")
        {
            var first = await service.UpdateAsync();
            var shard = release.Shards[0];
            var shardPath = Path.Combine(cache, "shards", shard.Hash + ".json");
            await File.WriteAllBytesAsync(shardPath, new byte[512 * 1024 + 1]);
            handler.SetRelease(await release.WithRevisionOnlyAsync());
            handler.ResetCounters();
            budgetScansBefore = service.ShardCacheBudgetScans; budgetReadsBefore = service.ShardCacheBudgetEnvelopeReads; budgetBytesBefore = service.ShardCacheBudgetEnvelopeBytes;
            shardParsesBefore = service.ShardJsonParseCount; shardParseBytesBefore = service.ShardJsonParseBytes;
            shardProcessingTicksBefore = service.ShardProcessingElapsedTicks; shardProcessingAllocatedBefore = service.ShardProcessingAllocatedBytes;
            var startTarget = Stopwatch.GetTimestamp(); var allocatedBefore = GC.GetTotalAllocatedBytes(true);
            var second = await service.UpdateAsync();
            targetDuration = Stopwatch.GetElapsedTime(startTarget).TotalMilliseconds; targetAllocated = GC.GetTotalAllocatedBytes(true) - allocatedBefore;
            if (!second.Changed || second.Catalog.Players.Count != first.Catalog.Players.Count || handler.ShardRequests != 1)
                throw new InvalidDataException("Oversized cache recovery mismatch.");
        }
        else
        {
            var first = await service.UpdateAsync();
            handler.FailManifest = true;
            handler.ResetCounters();
            budgetScansBefore = service.ShardCacheBudgetScans; budgetReadsBefore = service.ShardCacheBudgetEnvelopeReads; budgetBytesBefore = service.ShardCacheBudgetEnvelopeBytes;
            shardParsesBefore = service.ShardJsonParseCount; shardParseBytesBefore = service.ShardJsonParseBytes;
            shardProcessingTicksBefore = service.ShardProcessingElapsedTicks; shardProcessingAllocatedBefore = service.ShardProcessingAllocatedBytes;
            var startTarget = Stopwatch.GetTimestamp(); var allocatedBefore = GC.GetTotalAllocatedBytes(true);
            try { await service.UpdateAsync(); throw new InvalidDataException("Expected manifest request failure."); }
            catch (HttpRequestException) { }
            targetDuration = Stopwatch.GetElapsedTime(startTarget).TotalMilliseconds; targetAllocated = GC.GetTotalAllocatedBytes(true) - allocatedBefore;
            var cached = await service.LoadCachedAsync();
            if (cached?.DistributionRevision != first.Catalog.DistributionRevision) throw new InvalidDataException("Failed update replaced the active generation.");
        }
        var bytes = handler.ManifestBytes + handler.ShardBytes;
        var shardStageMs = (service.ShardProcessingElapsedTicks - shardProcessingTicksBefore) * 1000d / Stopwatch.Frequency;
        var shardStageAllocated = service.ShardProcessingAllocatedBytes - shardProcessingAllocatedBefore;
        return new SampleExtra(bytes, release.PlayerCount, $"manifestRequests={handler.ManifestRequests};shardRequests={handler.ShardRequests};manifestBytes={handler.ManifestBytes};shardBytes={handler.ShardBytes};shardJsonParses={service.ShardJsonParseCount - shardParsesBefore};shardJsonBytes={service.ShardJsonParseBytes - shardParseBytesBefore};shardStageMs={shardStageMs:F3};shardStageAllocatedBytes={shardStageAllocated};budgetScans={service.ShardCacheBudgetScans - budgetScansBefore};budgetEnvelopeReads={service.ShardCacheBudgetEnvelopeReads - budgetReadsBefore};budgetEnvelopeBytes={service.ShardCacheBudgetEnvelopeBytes - budgetBytesBefore};cache={mode}", targetDuration, targetAllocated);
    }
    finally { if (Directory.Exists(cache)) Directory.Delete(cache, recursive: true); }
}

static void VerifyCatalog(PlayerCatalogDocument catalog, Release release)
{
    if (catalog.DistributionRevision != release.Revision || catalog.Players.Count != release.PlayerCount)
        throw new InvalidDataException("Revision 11 candidate verification failed.");
}

static long DatabaseBytes(string path) => Directory.GetFiles(Path.GetDirectoryName(path)!, Path.GetFileName(path) + "*").Sum(file => new FileInfo(file).Length);

string TempDb(int iteration, string mode, int size)
{
    var dir = temporaryDirectories.Create("onerugbynavi2-b12-sqlite-");
    return Path.Combine(dir, $"{mode}-{size}-{iteration}.db");
}

static void VerifyTemporaryDirectoryCleanup()
{
    string? ownedRoot = null;
    try
    {
        using var owner = new TemporaryDirectoryRegistry();
        ownedRoot = owner.Create("onerugbynavi2-batch19-cleanup-check-");
        File.WriteAllText(Path.Combine(ownedRoot, "owned.txt"), "owned");
        throw new InvalidOperationException("Injected performance measurement failure.");
    }
    catch (InvalidOperationException ex) when (ex.Message == "Injected performance measurement failure.") { }
    if (ownedRoot is null || Directory.Exists(ownedRoot)) throw new InvalidDataException("Owned temporary root survived exception cleanup.");
    Console.WriteLine("Owned temporary root was removed after an injected failure.");
}

static void VerifyMeasurementConsistency()
{
    ValidateMeasurementConsistency([new Measurement("fixture", 0, [1], 1, 1, 1, 1, 0, 10, 1,
        "database-growth-bytes=10")]);
    try
    {
        ValidateMeasurementConsistency([new Measurement("fixture", 0, [1], 1, 1, 1, 1, 0, 10, 1,
            "database-growth-bytes=9")]);
        throw new InvalidDataException("Measurement consistency guard accepted a mismatch.");
    }
    catch (InvalidDataException ex) when (ex.Message.Contains("does not match", StringComparison.Ordinal)) { }
    Console.WriteLine("Measurement summary/detail consistency guard passed its mismatch fixture.");
}

static void ValidateMeasurementConsistency(IEnumerable<Measurement> measurements)
{
    const string marker = "database-growth-bytes=";
    foreach (var measurement in measurements)
    {
        var offset = measurement.Detail.IndexOf(marker, StringComparison.Ordinal);
        if (offset < 0) continue;
        var valueStart = offset + marker.Length;
        var valueEnd = measurement.Detail.IndexOf(';', valueStart);
        var value = measurement.Detail[valueStart..(valueEnd < 0 ? measurement.Detail.Length : valueEnd)];
        if (!long.TryParse(value, out var detailBytes) || detailBytes != measurement.ExtraBytes)
            throw new InvalidDataException($"Measurement summary/detail database byte count does not match for {measurement.Case}.");
    }
}

static ScheduleFetcher.Item LegacyMatch(string season, int i) => new() { SeasonKey = season, SeasonLabel = "synthetic", CategoryCode = "D1", Division = "DIV1", Round = $"Round {i / 10 + 1}", Date = "2027-01-01", Kickoff = "14:00", Home = $"Home {i % 30}", Away = $"Away {(i + 1) % 30}", MatchId = $"legacy-{season}-{i}", SourceUrl = "https://example.test/schedule" };
static double Percentile(double[] sorted, double p) => sorted[Math.Clamp((int)Math.Ceiling(p * sorted.Length) - 1, 0, sorted.Length - 1)];
static string? GetArg(string[] values, string key) { var index = Array.IndexOf(values, key); return index >= 0 && index + 1 < values.Length ? values[index + 1] : null; }
static string FindRepositoryRoot() { for (var d = new DirectoryInfo(Environment.CurrentDirectory); d is not null; d = d.Parent) if (File.Exists(Path.Combine(d.FullName, "OneRugbyNavi2.sln"))) return d.FullName; throw new DirectoryNotFoundException("Run from repository root."); }

sealed record SampleExtra(long Bytes, int Records, string Detail, double? DurationMs = null, long? AllocatedBytes = null);
sealed record Measurement(string Case, int Warmups, List<double> Samples, double P50Ms, double P95Ms, double MinMs, double MaxMs, double AllocatedBytesPerIteration, long ExtraBytes, int Records, string Detail);

sealed class TemporaryDirectoryRegistry : IDisposable
{
    private readonly HashSet<string> _ownedRoots = new(StringComparer.Ordinal);

    public string Create(string prefix)
    {
        var path = Path.Combine(Path.GetTempPath(), prefix + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        _ownedRoots.Add(path);
        return path;
    }

    public void Dispose()
    {
        try { SqliteConnection.ClearAllPools(); }
        catch (Exception exception) { Console.Error.WriteLine($"Could not clear measurement SQLite pools: {exception.Message}"); }
        foreach (var path in _ownedRoots)
        {
            try { if (Directory.Exists(path)) Directory.Delete(path, recursive: true); }
            catch (Exception exception) { Console.Error.WriteLine($"Could not remove owned measurement directory '{path}': {exception.Message}"); }
        }
        _ownedRoots.Clear();
    }
}

sealed class Release
{
    public required byte[] ManifestBytes { get; init; }
    public required Dictionary<string, byte[]> Files { get; init; }
    public required List<ShardInfo> Shards { get; init; }
    public required long Revision { get; init; }
    public required int PlayerCount { get; init; }
    public static async Task<Release> LoadAsync(string manifestPath)
    {
        var bytes = await File.ReadAllBytesAsync(manifestPath);
        using var doc = JsonDocument.Parse(bytes);
        var root = doc.RootElement;
        var files = new Dictionary<string, byte[]>(StringComparer.Ordinal) { ["manifest.json"] = bytes };
        var shards = new List<ShardInfo>();
        foreach (var s in root.GetProperty("shards").EnumerateArray())
        {
            var path = s.GetProperty("path").GetString()!;
            var full = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(manifestPath)!, path.Replace('/', Path.DirectorySeparatorChar)));
            var content = await File.ReadAllBytesAsync(full);
            files[path] = content;
            shards.Add(new ShardInfo(path, s.GetProperty("sha256").GetString()!, content.Length));
        }
        return new Release { ManifestBytes = bytes, Files = files, Shards = shards, Revision = root.GetProperty("revision").GetInt64(), PlayerCount = root.GetProperty("playerCount").GetInt32() };
    }
    public async Task<Release> WithRevisionOnlyAsync()
        => await CreateChangedAsync(0);
    public async Task<Release> WithChangedShardsAsync(bool all)
        => await CreateChangedAsync(all ? Shards.Count : 1);
    private async Task<Release> CreateChangedAsync(int changedCount)
    {
        var manifest = JsonNode.Parse(ManifestBytes)!.AsObject();
        manifest["revision"] = Revision + 1;
        manifest["updatedAtUtc"] = DateTimeOffset.UtcNow.ToString("O");
        var files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        var shards = new List<ShardInfo>();
        var descriptors = manifest["shards"]!.AsArray();
        for (var i = 0; i < Shards.Count; i++)
        {
            var old = Shards[i];
            var bytes = Files[old.Path];
            var path = old.Path;
            if (i < changedCount)
            {
                var shardRoot = JsonNode.Parse(bytes)!.AsObject();
                var player = shardRoot["players"]!.AsArray()[0]!.AsObject();
                player["nameJa"] = player["nameJa"]!.GetValue<string>() + "・更新";
                bytes = JsonSerializer.SerializeToUtf8Bytes(shardRoot);
                var hash = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
                path = Path.GetDirectoryName(path)!.Replace('\\', '/') + "/" + hash + ".json";
                descriptors[i]!["path"] = path;
                descriptors[i]!["sha256"] = hash;
                descriptors[i]!["byteLength"] = bytes.Length;
            }
            files[path] = bytes;
            shards.Add(new ShardInfo(path, i < changedCount ? descriptors[i]!["sha256"]!.GetValue<string>() : old.Hash, bytes.Length));
        }
        var manifestBytes = JsonSerializer.SerializeToUtf8Bytes(manifest);
        files["manifest.json"] = manifestBytes;
        return new Release { ManifestBytes = manifestBytes, Files = files, Shards = shards, Revision = Revision + 1, PlayerCount = PlayerCount };
    }
}
sealed record ShardInfo(string Path, string Hash, int Length);

sealed class ReleaseHandler(Release release) : HttpMessageHandler
{
    public int ManifestRequests { get; private set; }
    public int ShardRequests { get; private set; }
    public long ManifestBytes { get; private set; }
    public long ShardBytes { get; private set; }
    public bool FailManifest { get; set; }
    public void ResetCounters() { ManifestRequests = 0; ShardRequests = 0; ManifestBytes = 0; ShardBytes = 0; }
    private Release _release = release;
    public void SetRelease(Release next) => _release = next;
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var current = _release;
        var path = Uri.UnescapeDataString(request.RequestUri!.AbsolutePath);
        if (path.EndsWith("/manifest.json", StringComparison.Ordinal))
        {
            ManifestRequests++;
            if (FailManifest) return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.ServiceUnavailable) { RequestMessage = request });
            ManifestBytes += current.ManifestBytes.Length;
            return Task.FromResult(Reply(current.ManifestBytes, request));
        }
        foreach (var shard in current.Shards)
        {
            if (!path.EndsWith("/" + shard.Path, StringComparison.Ordinal)) continue;
            ShardRequests++;
            var bytes = current.Files[shard.Path]; ShardBytes += bytes.Length;
            return Task.FromResult(Reply(bytes, request));
        }
        return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.NotFound) { RequestMessage = request });
    }
    private static HttpResponseMessage Reply(byte[] bytes, HttpRequestMessage request) => new(System.Net.HttpStatusCode.OK) { Content = new ByteArrayContent(bytes), RequestMessage = request };
}
