using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Collections.Concurrent;
using System.Diagnostics;

namespace OneRugbyNavi2;

/// <summary>Fetches and atomically activates a complete, immutable v2 player-data generation.</summary>
public sealed class PlayerCatalogDistributionService
{
    private const int MaximumManifestBytes = 128 * 1024;
    private const int MaximumShardBytes = 512 * 1024;
    private const int MaximumTotalBytes = 16 * 1024 * 1024;
    private const int MaximumPlayers = 20_000;
    private const int MaximumEnvelopeBytes = 32 * 1024 * 1024;
    private const long MaximumCachedShardBytes = 32L * 1024 * 1024;
    private const string CacheEnvelopeName = "player-data-v2-current.json";
    private const string PreviousEnvelopeName = "player-data-v2-previous.json";
    private const string V2InstalledMarkerName = "player-data-v2-installed";
    private static readonly ConcurrentDictionary<string, Lazy<Task<PlayerCatalogUpdateResult>>> InFlight = new(StringComparer.Ordinal);
    private static readonly Uri RawBase = new("https://raw.githubusercontent.com/tksapec/OneRugbyNavi2/player-data/player-data/");
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true,
        MaxDepth = 32
    };

    public static Uri DefaultManifestUri { get; } = new(RawBase, "manifest.json");

    private readonly HttpClient _httpClient;
    private readonly string _cacheDirectory;
    private readonly Action<string> _deleteShardFile;
    private readonly long _maximumCachedShardBytes;
    private readonly SemaphoreSlim _shardCacheGate = new(1, 1);
    private ShardCacheBudget? _shardCacheBudget;
    private int _shardCacheBudgetScans;
    private int _shardCacheBudgetEnvelopeReads;
    private long _shardCacheBudgetEnvelopeBytes;
    private int _shardJsonParseCount;
    private long _shardJsonParseBytes;
    private long _shardProcessingElapsedTicks;
    private long _shardProcessingAllocatedBytes;

    internal int ShardCacheBudgetScans => Volatile.Read(ref _shardCacheBudgetScans);
    internal int ShardCacheBudgetEnvelopeReads => Volatile.Read(ref _shardCacheBudgetEnvelopeReads);
    internal long ShardCacheBudgetEnvelopeBytes => Interlocked.Read(ref _shardCacheBudgetEnvelopeBytes);
    internal int ShardJsonParseCount => Volatile.Read(ref _shardJsonParseCount);
    internal long ShardJsonParseBytes => Interlocked.Read(ref _shardJsonParseBytes);
    internal long ShardProcessingElapsedTicks => Interlocked.Read(ref _shardProcessingElapsedTicks);
    internal long ShardProcessingAllocatedBytes => Interlocked.Read(ref _shardProcessingAllocatedBytes);

    public PlayerCatalogDistributionService(HttpClient httpClient, string cacheDirectory)
        : this(httpClient, cacheDirectory, File.Delete, MaximumCachedShardBytes)
    {
    }

    internal PlayerCatalogDistributionService(HttpClient httpClient, string cacheDirectory, Action<string> deleteShardFile)
        : this(httpClient, cacheDirectory, deleteShardFile, MaximumCachedShardBytes)
    {
    }

    internal PlayerCatalogDistributionService(HttpClient httpClient, string cacheDirectory, Action<string> deleteShardFile,
        long maximumCachedShardBytes)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        ArgumentException.ThrowIfNullOrWhiteSpace(cacheDirectory);
        _cacheDirectory = Path.GetFullPath(cacheDirectory);
        _deleteShardFile = deleteShardFile ?? throw new ArgumentNullException(nameof(deleteShardFile));
        if (maximumCachedShardBytes < 0) throw new ArgumentOutOfRangeException(nameof(maximumCachedShardBytes));
        _maximumCachedShardBytes = maximumCachedShardBytes;
    }

    public async Task<PlayerCatalogUpdateResult> UpdateAsync(CancellationToken cancellationToken = default)
    {
        var gateKey = _cacheDirectory;
        // The shared update belongs to the cache directory, not to the lifetime of the page
        // that happened to start it. Individual callers can cancel only their wait below.
        var candidate = new Lazy<Task<PlayerCatalogUpdateResult>>(() => UpdateCoreAsync(CancellationToken.None), LazyThreadSafetyMode.ExecutionAndPublication);
        var active = InFlight.GetOrAdd(gateKey, candidate);
        var update = active.Value;
        _ = update.ContinueWith(_ => InFlight.TryRemove(new KeyValuePair<string, Lazy<Task<PlayerCatalogUpdateResult>>>(gateKey, active)),
            CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        return await update.WaitAsync(cancellationToken).ConfigureAwait(false);
    }

    public static bool WasV2Installed(string cacheDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cacheDirectory);
        var root = Path.GetFullPath(cacheDirectory);
        return File.Exists(Path.Combine(root, V2InstalledMarkerName)) || File.Exists(Path.Combine(root, CacheEnvelopeName)) ||
               File.Exists(Path.Combine(root, PreviousEnvelopeName));
    }

    private async Task<PlayerCatalogUpdateResult> UpdateCoreAsync(CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(45));
        byte[] manifestBytes;
        try { manifestBytes = await FetchAsync(DefaultManifestUri, MaximumManifestBytes, timeout.Token).ConfigureAwait(false); }
        catch (HttpRequestException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        { throw new PlayerCatalogDistributionUnavailableException("The v2 player data manifest has not been published yet.", ex); }
        var manifestJson = DecodeUtf8(manifestBytes);
        var manifest = ParseManifest(manifestJson);
        var cached = await LoadEnvelopeAsync(timeout.Token).ConfigureAwait(false);
        if (cached is not null)
        {
            var cachedManifest = ParseManifest(cached.ManifestJson);
            if (manifest.Revision < cachedManifest.Revision)
                throw new InvalidDataException("The downloaded player data revision is older than the active revision.");
            if (manifest.Revision == cachedManifest.Revision)
            {
                if (!string.Equals(manifestJson, cached.ManifestJson, StringComparison.Ordinal))
                    throw new InvalidDataException("The same player data revision points to different shard contents.");
                if (string.IsNullOrEmpty(cached.ManifestSha256) || string.IsNullOrEmpty(cached.CatalogSha256))
                    await ActivateEnvelopeAsync(JsonSerializer.SerializeToUtf8Bytes(CreateEnvelope(cached.ManifestJson, cached.CatalogJson), JsonOptions), timeout.Token).ConfigureAwait(false);
                return new PlayerCatalogUpdateResult(cached.Catalog, DateTimeOffset.UtcNow, false);
            }
        }

        // The active/previous envelopes can change between update calls. Rebuild the
        // protected set once per generation update, then maintain its byte total while
        // the shard gate serializes writes; never parse both large envelopes per shard.
        _shardCacheBudget = null;
        var shardBytesByIndex = new byte[manifest.Shards.Count][];
        await Parallel.ForEachAsync(Enumerable.Range(0, manifest.Shards.Count),
            new ParallelOptions { MaxDegreeOfParallelism = 4, CancellationToken = timeout.Token },
            async (index, token) => shardBytesByIndex[index] = await LoadOrFetchShardAsync(manifest.Shards[index], token).ConfigureAwait(false))
            .ConfigureAwait(false);

        var allPlayers = new List<PlayerRecord>(manifest.PlayerCount);
        var seenIds = new HashSet<string>(StringComparer.Ordinal);
        var seenLeagueOneIds = new HashSet<string>(StringComparer.Ordinal);
        var teamDefinitions = manifest.Teams.ToDictionary(team => team.TeamId, StringComparer.Ordinal);
        var activeShardCount = 0;
        var archivedShardCount = 0;
        var allBytes = 0;
        var shardProcessingStarted = Stopwatch.GetTimestamp();
        var shardProcessingAllocated = GC.GetTotalAllocatedBytes(false);
        for (var shardIndex = 0; shardIndex < manifest.Shards.Count; shardIndex++)
        {
            timeout.Token.ThrowIfCancellationRequested();
            var shard = manifest.Shards[shardIndex];
            var bytes = shardBytesByIndex[shardIndex];
            allBytes = checked(allBytes + bytes.Length);
            if (allBytes > MaximumTotalBytes)
                throw new InvalidDataException("The player data generation exceeds the allowed total size.");
            if (bytes.Length != shard.ByteLength || !string.Equals(Sha256(bytes), shard.Sha256, StringComparison.Ordinal))
                throw new InvalidDataException($"Player data shard integrity check failed: {shard.Path}");

            Interlocked.Increment(ref _shardJsonParseCount);
            Interlocked.Add(ref _shardJsonParseBytes, bytes.Length);
            using var document = JsonDocument.Parse(bytes, new JsonDocumentOptions { MaxDepth = 32 });
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                GetInt(root, "schemaVersion") != 2 || GetString(root, "season") != manifest.Season ||
                GetNullableString(root, "teamId") != shard.TeamId)
                throw new InvalidDataException($"Player data shard generation does not match its manifest: {shard.Path}");
            if (!root.TryGetProperty("players", out var playerArray) || playerArray.ValueKind != JsonValueKind.Array ||
                playerArray.GetArrayLength() != shard.PlayerCount)
                throw new InvalidDataException($"Player data shard count does not match its manifest: {shard.Path}");
            foreach (var element in playerArray.EnumerateArray())
            {
                ValidatePlayerShape(element);
                var player = element.Deserialize<PlayerRecord>(JsonOptions)
                    ?? throw new InvalidDataException("A player data shard contains a null player.");
                AddValidatedPlayer(player, shard, manifest, teamDefinitions, seenIds, seenLeagueOneIds, allPlayers,
                    ref activeShardCount, ref archivedShardCount);
            }
        }
        Interlocked.Add(ref _shardProcessingElapsedTicks, Stopwatch.GetTimestamp() - shardProcessingStarted);
        Interlocked.Add(ref _shardProcessingAllocatedBytes, GC.GetTotalAllocatedBytes(false) - shardProcessingAllocated);

        if (allPlayers.Count != manifest.PlayerCount || allPlayers.Count > MaximumPlayers)
            throw new InvalidDataException("The manifest player count does not match the complete generation.");
        if (activeShardCount != manifest.ActivePlayerCount || archivedShardCount != manifest.ArchivePlayerCount)
            throw new InvalidDataException("The manifest lifecycle summary does not match the complete generation.");
        if (!manifest.Teams.Select(team => team.TeamId).ToHashSet(StringComparer.Ordinal)
                .SetEquals(manifest.Shards.Where(shard => shard.TeamId is not null).Select(shard => shard.TeamId!)))
            throw new InvalidDataException("The team definitions and team shard list do not match.");

        var updatedAt = DateTimeOffset.Parse(manifest.UpdatedAtUtc, System.Globalization.CultureInfo.InvariantCulture);
        var catalog = new PlayerCatalogDocument
        {
            SchemaVersion = 1,
            Season = manifest.Season,
            CatalogRevision = updatedAt.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
            DistributionFormatVersion = 2,
            DistributionRevision = manifest.Revision,
            DistributionUpdatedAtUtc = updatedAt,
            CategoryDefinitions = manifest.CategoryDefinitions.ToDictionary(pair => pair.Key, pair => pair.Value.ToList(), StringComparer.Ordinal),
            LegacyCategoryCodes = manifest.LegacyCategoryCodes.ToDictionary(pair => pair.Key, pair => pair.Value.ToList(), StringComparer.Ordinal),
            Players = allPlayers
        };
        var catalogJson = JsonSerializer.Serialize(catalog, JsonOptions);
        if (!PlayerCatalogParser.TryValidate(catalog, out var errors, allowSafeUnknownCategories: true))
            throw new InvalidDataException(string.Join(Environment.NewLine, errors));
        var parsedCatalog = WithVerifiedTeamCatalog(catalog, manifest);

        var envelope = JsonSerializer.SerializeToUtf8Bytes(CreateEnvelope(manifestJson, catalogJson), JsonOptions);
        Directory.CreateDirectory(_cacheDirectory);
        await ActivateEnvelopeAsync(envelope, timeout.Token).ConfigureAwait(false);
        try { await WriteMarkerAsync(timeout.Token).ConfigureAwait(false); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        catch (OperationCanceledException) { }
        using (var cleanupTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(3)))
        {
            try { await CleanupShardCacheAsync(cleanupTimeout.Token).ConfigureAwait(false); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (OperationCanceledException) { }
        }
        return new PlayerCatalogUpdateResult(parsedCatalog, DateTimeOffset.UtcNow, true, HasNewerData: true);
    }

    private static void AddValidatedPlayer(PlayerRecord player, ShardDescriptor shard, CatalogManifest manifest,
        IReadOnlyDictionary<string, TeamDefinition> teamDefinitions, HashSet<string> seenIds, HashSet<string> seenLeagueOneIds,
        List<PlayerRecord> allPlayers, ref int activeShardCount, ref int archivedShardCount)
    {
        if (string.IsNullOrWhiteSpace(player.PlayerId) || !seenIds.Add(player.PlayerId))
            throw new InvalidDataException($"Blank or duplicate playerId in v2 data: {player.PlayerId}");
        if (shard.TeamId is not null &&
            (!string.Equals(player.CurrentTeamId, shard.TeamId, StringComparison.Ordinal) || player.LifecycleStatus != "active" ||
             !teamDefinitions.TryGetValue(shard.TeamId, out var teamDefinition) || player.Division != teamDefinition.Division))
            throw new InvalidDataException($"A player is stored in the wrong team shard: {player.PlayerId}");
        if (shard.TeamId is null && player.LifecycleStatus == "active")
            throw new InvalidDataException($"An active player is stored in the archive shard: {player.PlayerId}");
        if (shard.TeamId is null) archivedShardCount++;
        else activeShardCount++;
        if (!string.IsNullOrWhiteSpace(player.LeagueOnePlayerId) && !seenLeagueOneIds.Add(player.LeagueOnePlayerId))
            throw new InvalidDataException($"Duplicate League One player ID in v2 data: {player.LeagueOnePlayerId}");
        ValidateSources(player);
        ValidateCategories(player, manifest.CategoryDefinitions, manifest.LegacyCategoryCodes);
        allPlayers.Add(player);
    }

    public async Task<PlayerCatalogDocument?> LoadCachedAsync(CancellationToken cancellationToken = default)
        => (await LoadEnvelopeAsync(cancellationToken).ConfigureAwait(false))?.Catalog;

    public static async Task<PlayerCatalogDocument?> LoadCachedCatalogAsync(string cacheDirectory, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cacheDirectory);
        var root = Path.GetFullPath(cacheDirectory);
        return (await ReadEnvelopePathAsync(Path.Combine(root, CacheEnvelopeName), cancellationToken).ConfigureAwait(false)
             ?? await ReadEnvelopePathAsync(Path.Combine(root, PreviousEnvelopeName), cancellationToken).ConfigureAwait(false))?.Catalog;
    }

    private async Task<byte[]> LoadOrFetchShardAsync(ShardDescriptor shard, CancellationToken cancellationToken)
    {
        var shardDirectory = Path.Combine(_cacheDirectory, "shards");
        var cachedPath = Path.Combine(shardDirectory, shard.Sha256 + ".json");
        try
        {
            if (File.Exists(cachedPath))
            {
                if (new FileInfo(cachedPath).Length > MaximumShardBytes) throw new InvalidDataException("Cached shard exceeds the allowed size.");
                var cachedBytes = await File.ReadAllBytesAsync(cachedPath, cancellationToken).ConfigureAwait(false);
                if (cachedBytes.Length == shard.ByteLength && Sha256(cachedBytes) == shard.Sha256)
                    return cachedBytes;
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        catch (InvalidDataException) { }

        var relative = string.Join('/', shard.Path.Split('/').Select(Uri.EscapeDataString));
        var bytes = await FetchAsync(new Uri(RawBase, relative), MaximumShardBytes, cancellationToken).ConfigureAwait(false);
        if (bytes.Length != shard.ByteLength || Sha256(bytes) != shard.Sha256)
            throw new InvalidDataException($"Player data shard integrity check failed: {shard.Path}");
        await _shardCacheGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var previousLength = File.Exists(cachedPath) ? new FileInfo(cachedPath).Length : 0;
            var persist = await EnforceShardCacheBudgetAsync(bytes.Length, shard.Sha256, previousLength, cancellationToken).ConfigureAwait(false);
            if (persist)
            {
                Directory.CreateDirectory(shardDirectory);
                await PlayerCatalogCache.SaveAtomicallyAsync(cachedPath, DecodeUtf8(bytes), cancellationToken).ConfigureAwait(false);
                if (_shardCacheBudget is { } budget) budget.TotalBytes += bytes.Length - previousLength;
            }
        }
        finally { _shardCacheGate.Release(); }
        return bytes;
    }

    private async Task<CacheEnvelope?> LoadEnvelopeAsync(CancellationToken cancellationToken)
    {
        return await ReadEnvelopePathAsync(Path.Combine(_cacheDirectory, CacheEnvelopeName), cancellationToken).ConfigureAwait(false)
            ?? await ReadEnvelopePathAsync(Path.Combine(_cacheDirectory, PreviousEnvelopeName), cancellationToken).ConfigureAwait(false);
    }

    private static async Task<CacheEnvelope?> ReadEnvelopePathAsync(string path, CancellationToken cancellationToken)
    {
        try
        {
            if (!File.Exists(path) || new FileInfo(path).Length > MaximumEnvelopeBytes) return null;
            var json = await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
            var envelope = JsonSerializer.Deserialize<CacheEnvelope>(json, JsonOptions);
            if (envelope is null || string.IsNullOrWhiteSpace(envelope.ManifestJson) || string.IsNullOrWhiteSpace(envelope.CatalogJson)) return null;
            var hasManifestHash = !string.IsNullOrEmpty(envelope.ManifestSha256);
            var hasCatalogHash = !string.IsNullOrEmpty(envelope.CatalogSha256);
            if (hasManifestHash != hasCatalogHash) return null;
            if (hasManifestHash && (Sha256(Encoding.UTF8.GetBytes(envelope.ManifestJson)) != envelope.ManifestSha256 ||
                                    Sha256(Encoding.UTF8.GetBytes(envelope.CatalogJson)) != envelope.CatalogSha256)) return null;

            var manifest = ParseManifest(envelope.ManifestJson);
            if (!PlayerCatalogParser.TryParse(envelope.CatalogJson, out var catalog, out _, allowSafeUnknownCategories: true) ||
                catalog.DistributionFormatVersion != 2 || catalog.DistributionRevision != manifest.Revision ||
                catalog.Season != manifest.Season || catalog.Players.Count != manifest.PlayerCount ||
                !CacheCatalogMatchesManifest(catalog, manifest)) return null;
            catalog = WithVerifiedTeamCatalog(catalog, manifest);
            return envelope with { Catalog = catalog };
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
        catch (JsonException) { return null; }
        catch (InvalidDataException) { return null; }
        catch (FormatException) { return null; }
    }

    private static PlayerCatalogDocument WithVerifiedTeamCatalog(PlayerCatalogDocument catalog, CatalogManifest manifest)
        => new()
        {
            SchemaVersion = catalog.SchemaVersion,
            Season = catalog.Season,
            CatalogRevision = catalog.CatalogRevision,
            DistributionFormatVersion = catalog.DistributionFormatVersion,
            DistributionRevision = catalog.DistributionRevision,
            DistributionUpdatedAtUtc = catalog.DistributionUpdatedAtUtc,
            CategoryDefinitions = catalog.CategoryDefinitions,
            LegacyCategoryCodes = catalog.LegacyCategoryCodes,
            Players = catalog.Players,
            VerifiedTeamCatalog = new VerifiedSeasonTeamCatalog(manifest.Season, manifest.Revision,
                manifest.Teams.Select(team => new VerifiedTeamDefinition(team.TeamId, team.Name, team.Division)).ToArray())
        };

    private static bool CacheCatalogMatchesManifest(PlayerCatalogDocument catalog, CatalogManifest manifest)
    {
        var teams = manifest.Teams.ToDictionary(team => team.TeamId, StringComparer.Ordinal);
        var active = 0;
        var archived = 0;
        var leagueIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var player in catalog.Players)
        {
            if (player.LifecycleStatus == "active")
            {
                active++;
                if (!teams.TryGetValue(player.CurrentTeamId, out var team) || player.Division != team.Division) return false;
            }
            else archived++;
            if (!string.IsNullOrWhiteSpace(player.LeagueOnePlayerId) && !leagueIds.Add(player.LeagueOnePlayerId)) return false;
            try
            {
                ValidateSources(player);
                ValidateCategories(player, manifest.CategoryDefinitions, manifest.LegacyCategoryCodes);
            }
            catch (InvalidDataException) { return false; }
        }
        return active == manifest.ActivePlayerCount && archived == manifest.ArchivePlayerCount &&
               catalog.CategoryDefinitions is not null && catalog.LegacyCategoryCodes is not null &&
               DefinitionsEqual(catalog.CategoryDefinitions, manifest.CategoryDefinitions) &&
               DefinitionsEqual(catalog.LegacyCategoryCodes, manifest.LegacyCategoryCodes);
    }

    private static bool DefinitionsEqual(IReadOnlyDictionary<string, List<string>>? actual, IReadOnlyDictionary<string, string[]> expected)
        => actual is not null && actual.Count == expected.Count && expected.All(pair => actual.TryGetValue(pair.Key, out var codes) &&
            codes is not null &&
            codes.SequenceEqual(pair.Value, StringComparer.Ordinal));

    private static CacheEnvelope CreateEnvelope(string manifestJson, string catalogJson)
        => new(manifestJson, catalogJson, Sha256(Encoding.UTF8.GetBytes(manifestJson)), Sha256(Encoding.UTF8.GetBytes(catalogJson)));

    internal async Task ActivateEnvelopeAsync(byte[] envelopeJson, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(envelopeJson);
        ValidateSerializedEnvelopeSize(envelopeJson.Length);
        Directory.CreateDirectory(_cacheDirectory);
        var current = Path.Combine(_cacheDirectory, CacheEnvelopeName);
        var next = current + ".next";
        var previous = Path.Combine(_cacheDirectory, PreviousEnvelopeName);
        await PlayerCatalogCache.SaveAtomicallyAsync(next, envelopeJson, cancellationToken).ConfigureAwait(false);
        try
        {
            if (await ReadEnvelopePathAsync(current, cancellationToken).ConfigureAwait(false) is not null)
            {
                var previousTemp = previous + ".next";
                File.Copy(current, previousTemp, overwrite: true);
                File.Move(previousTemp, previous, overwrite: true);
            }
            File.Move(next, current, overwrite: true);
        }
        finally { try { if (File.Exists(next)) File.Delete(next); } catch (IOException) { } }
    }

    internal static void ValidateSerializedEnvelopeSize(int byteCount)
    {
        if (byteCount < 0 || byteCount > MaximumEnvelopeBytes)
            throw new InvalidDataException($"The serialized player-data envelope exceeds the {MaximumEnvelopeBytes}-byte cache limit.");
    }

    private async Task WriteMarkerAsync(CancellationToken cancellationToken)
        => await PlayerCatalogCache.SaveAtomicallyAsync(Path.Combine(_cacheDirectory, V2InstalledMarkerName), "formatVersion=2", cancellationToken).ConfigureAwait(false);

    private async Task<bool> EnforceShardCacheBudgetAsync(int incomingBytes, string replacementHash, long replacementLength,
        CancellationToken cancellationToken)
    {
        var directory = Path.Combine(_cacheDirectory, "shards");
        if (!Directory.Exists(directory)) return true;
        var budget = _shardCacheBudget;
        if (budget is null)
        {
            Interlocked.Increment(ref _shardCacheBudgetScans);
            var protectedHashes = new HashSet<string>(StringComparer.Ordinal);
            foreach (var envelopeName in new[] { CacheEnvelopeName, PreviousEnvelopeName })
            {
                var envelopePath = Path.Combine(_cacheDirectory, envelopeName);
                try
                {
                    if (!File.Exists(envelopePath) || new FileInfo(envelopePath).Length > MaximumEnvelopeBytes) continue;
                    Interlocked.Increment(ref _shardCacheBudgetEnvelopeReads);
                    Interlocked.Add(ref _shardCacheBudgetEnvelopeBytes, new FileInfo(envelopePath).Length);
                    var raw = await File.ReadAllTextAsync(envelopePath, cancellationToken).ConfigureAwait(false);
                    var envelope = JsonSerializer.Deserialize<CacheEnvelope>(raw, JsonOptions);
                    if (envelope is null) continue;
                    var manifest = ParseManifest(envelope.ManifestJson);
                    foreach (var shard in manifest.Shards) protectedHashes.Add(shard.Sha256);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidDataException or FormatException) { }
            }
            var files = new DirectoryInfo(directory).GetFiles("*.json");
            var protectedBytes = files.Where(file => protectedHashes.Contains(Path.GetFileNameWithoutExtension(file.Name))).Sum(file => file.Length);
            budget = new ShardCacheBudget(protectedHashes, files.Sum(file => file.Length), protectedBytes);
            _shardCacheBudget = budget;
        }
        foreach (var file in new DirectoryInfo(directory).GetFiles("*.json").OrderBy(file => file.LastWriteTimeUtc))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var hash = Path.GetFileNameWithoutExtension(file.Name);
            if (string.Equals(hash, replacementHash, StringComparison.Ordinal) || budget.ProtectedHashes.Contains(hash) ||
                budget.TotalBytes - replacementLength + incomingBytes <= _maximumCachedShardBytes) continue;
            var length = file.Length;
            try { _deleteShardFile(file.FullName); budget.TotalBytes -= length; }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        if (budget.TotalBytes - replacementLength + incomingBytes <= _maximumCachedShardBytes) return true;
        var protectedReplacementLength = budget.ProtectedHashes.Contains(replacementHash) ? replacementLength : 0;
        if (budget.ProtectedBytes - protectedReplacementLength + incomingBytes > _maximumCachedShardBytes)
            return false; // The validated generation still works in memory; shard files are a refetchable cache.
        if (budget.TotalBytes - replacementLength + incomingBytes > _maximumCachedShardBytes)
            throw new IOException("The player-data shard cache budget is full; active generations were preserved.");
        return true;
    }

    private async Task CleanupShardCacheAsync(CancellationToken cancellationToken)
    {
        var directory = Path.Combine(_cacheDirectory, "shards");
        if (!Directory.Exists(directory)) return;
        var referenced = new HashSet<string>(StringComparer.Ordinal);
        foreach (var envelopeName in new[] { CacheEnvelopeName, PreviousEnvelopeName })
        {
            var valid = await ReadEnvelopePathAsync(Path.Combine(_cacheDirectory, envelopeName), cancellationToken).ConfigureAwait(false);
            if (valid is null) continue;
            foreach (var shard in ParseManifest(valid.ManifestJson).Shards) referenced.Add(shard.Sha256);
        }
        foreach (var file in new DirectoryInfo(directory).GetFiles("*.json"))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (referenced.Contains(Path.GetFileNameWithoutExtension(file.Name))) continue;
            try { _deleteShardFile(file.FullName); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    private async Task<byte[]> FetchAsync(Uri uri, int maximumBytes, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        request.Headers.Accept.ParseAdd("application/json");
        using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        var finalUri = response.RequestMessage?.RequestUri ?? uri;
        if (finalUri.Scheme != Uri.UriSchemeHttps ||
            !string.Equals(finalUri.GetLeftPart(UriPartial.Authority), uri.GetLeftPart(UriPartial.Authority), StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(finalUri.AbsolutePath, uri.AbsolutePath, StringComparison.Ordinal) ||
            !string.IsNullOrEmpty(finalUri.UserInfo) || !string.IsNullOrEmpty(finalUri.Query) || !string.IsNullOrEmpty(finalUri.Fragment))
            throw new InvalidDataException("The player data host redirected to an unexpected URL.");
        if (response.Content.Headers.ContentLength is > 0 and var contentLength && contentLength > maximumBytes)
            throw new InvalidDataException("A player data response exceeds the allowed size.");
        await using var input = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        using var output = new MemoryStream();
        var buffer = new byte[32 * 1024];
        while (true)
        {
            var read = await input.ReadAsync(buffer, cancellationToken).ConfigureAwait(false);
            if (read == 0) break;
            if (output.Length + read > maximumBytes) throw new InvalidDataException("A player data response exceeds the allowed size.");
            await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
        }
        return output.ToArray();
    }

    private static CatalogManifest ParseManifest(string json)
    {
        using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 24 });
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object || GetInt(root, "formatVersion") != 2 || GetInt(root, "schemaVersion") != 2)
            throw new InvalidDataException("Unsupported player data manifest version.");
        var season = GetString(root, "season");
        if (!IsSeason(season)) throw new InvalidDataException("The player data manifest has an invalid season.");
        var revision = GetInt(root, "revision");
        if (revision < 1 || !DateTimeOffset.TryParse(GetString(root, "updatedAtUtc"), out var updatedAt) || updatedAt.Offset != TimeSpan.Zero)
            throw new InvalidDataException("The player data manifest has an invalid revision or timestamp.");
        var playerCount = GetInt(root, "playerCount");
        if (playerCount is < 1 or > MaximumPlayers) throw new InvalidDataException("The player data manifest has an invalid player count.");
        if (!root.TryGetProperty("summary", out var summary) || summary.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException("The player data manifest has no lifecycle summary.");
        var activePlayerCount = GetInt(summary, "activePlayerCount");
        var archivePlayerCount = GetInt(summary, "archivePlayerCount");
        if (activePlayerCount < 0 || archivePlayerCount < 0 || activePlayerCount + archivePlayerCount != playerCount)
            throw new InvalidDataException("The player data manifest lifecycle summary is inconsistent.");
        var teams = new List<TeamDefinition>();
        var teamIds = new HashSet<string>(StringComparer.Ordinal);
        if (!root.TryGetProperty("teams", out var teamArray) || teamArray.ValueKind != JsonValueKind.Array || teamArray.GetArrayLength() is < 1 or > 128)
            throw new InvalidDataException("The player data manifest has an invalid team list.");
        foreach (var element in teamArray.EnumerateArray())
        {
            var id = GetString(element, "teamId");
            if (!IsSafeId(id) || !teamIds.Add(id) || string.IsNullOrWhiteSpace(GetString(element, "name")) ||
                GetString(element, "division") is not ("DIV1" or "DIV2" or "DIV3"))
                throw new InvalidDataException("The player data manifest contains an invalid team definition.");
            teams.Add(new TeamDefinition(id, GetString(element, "name"), GetString(element, "division")));
        }
        var definitions = new Dictionary<string, string[]>(StringComparer.Ordinal);
        if (!root.TryGetProperty("categoryDefinitions", out var definitionRoot) || definitionRoot.ValueKind != JsonValueKind.Object ||
            !definitionRoot.TryGetProperty(season, out _))
            throw new InvalidDataException("The player data manifest has no category definitions for its season.");
        foreach (var definition in definitionRoot.EnumerateObject())
        {
            if (!IsSeason(definition.Name) || definition.Value.ValueKind != JsonValueKind.Array)
                throw new InvalidDataException("The player data manifest contains invalid category definitions.");
            if (definitions.ContainsKey(definition.Name))
                throw new InvalidDataException("The player data manifest contains duplicate category definitions.");
            var categoryCodes = definition.Value.EnumerateArray().Select(GetRequiredString).ToArray();
            if (categoryCodes.Length is < 1 or > 32 || categoryCodes.Any(code => !System.Text.RegularExpressions.Regex.IsMatch(code, "^[A-Z0-9-]{1,24}$")) ||
                categoryCodes.Distinct(StringComparer.Ordinal).Count() != categoryCodes.Length)
                throw new InvalidDataException("The player data manifest contains invalid category definitions.");
            definitions.Add(definition.Name, categoryCodes);
        }
        var legacyDefinitions = new Dictionary<string, string[]>(StringComparer.Ordinal);
        if (root.TryGetProperty("legacyCategoryCodes", out var legacyRoot))
        {
            if (legacyRoot.ValueKind != JsonValueKind.Object) throw new InvalidDataException("Invalid legacy category definitions.");
            foreach (var definition in legacyRoot.EnumerateObject())
            {
                if (!IsSeason(definition.Name) || definition.Value.ValueKind != JsonValueKind.Array || !definitions.ContainsKey(definition.Name))
                    throw new InvalidDataException("Invalid legacy category definitions.");
                if (legacyDefinitions.ContainsKey(definition.Name))
                    throw new InvalidDataException("Duplicate legacy category definitions.");
                var codes = definition.Value.EnumerateArray().Select(GetRequiredString).ToArray();
                if (codes.Any(code => !System.Text.RegularExpressions.Regex.IsMatch(code, "^[A-Z0-9-]{1,24}$")) ||
                    codes.Distinct(StringComparer.Ordinal).Count() != codes.Length ||
                    (definitions.TryGetValue(definition.Name, out var allowed) && codes.Intersect(allowed, StringComparer.Ordinal).Any()))
                    throw new InvalidDataException("Invalid legacy category definitions.");
                legacyDefinitions.Add(definition.Name, codes);
            }
        }

        var shards = new List<ShardDescriptor>();
        var paths = new HashSet<string>(StringComparer.Ordinal);
        var teamShardIds = new HashSet<string>(StringComparer.Ordinal);
        var totalCount = 0;
        var totalBytes = 0;
        if (!root.TryGetProperty("shards", out var shardArray) || shardArray.ValueKind != JsonValueKind.Array || shardArray.GetArrayLength() is < 1 or > 256)
            throw new InvalidDataException("The player data manifest has an invalid shard list.");
        foreach (var element in shardArray.EnumerateArray())
        {
            var path = GetString(element, "path");
            var teamId = GetNullableString(element, "teamId");
            var hash = GetString(element, "sha256");
            var bytes = GetInt(element, "byteLength");
            var count = GetInt(element, "playerCount");
            if (!IsSafeShardPath(path, season, teamId) || !paths.Add(path) ||
                !System.Text.RegularExpressions.Regex.IsMatch(hash, "^[0-9a-f]{64}$") ||
                !string.Equals(Path.GetFileNameWithoutExtension(path), hash, StringComparison.Ordinal) ||
                bytes is < 1 or > MaximumShardBytes || count is < 0 or > MaximumPlayers)
                throw new InvalidDataException("The player data manifest contains an invalid shard descriptor.");
            if (teamId is not null && (!teamIds.Contains(teamId) || !teamShardIds.Add(teamId)))
                throw new InvalidDataException("The player data manifest contains an unknown or repeated team shard.");
            totalCount = checked(totalCount + count);
            totalBytes = checked(totalBytes + bytes);
            if (totalBytes > MaximumTotalBytes) throw new InvalidDataException("The player data generation exceeds the allowed total size.");
            shards.Add(new ShardDescriptor(path, teamId, hash, bytes, count));
        }
        if (totalCount != playerCount || !teamIds.SetEquals(teamShardIds))
            throw new InvalidDataException("Team coverage or shard counts disagree with the manifest.");
        return new CatalogManifest(season, revision, GetString(root, "updatedAtUtc"), teams, definitions, legacyDefinitions,
            shards, playerCount, activePlayerCount, archivePlayerCount);
    }

    private static bool IsSafeShardPath(string path, string season, string? teamId)
    {
        if (string.IsNullOrWhiteSpace(path) || path.Length > 240 || path.Contains('\\') || path.Contains('%') || path.Contains(':')) return false;
        var parts = path.Split('/');
        if (parts.Any(part => part.Length == 0 || part is "." or "..")) return false;
        if (teamId is null)
            return parts.Length == 4 && parts[0] == "snapshots" && parts[1] == season && parts[2] == "archive" && parts[3].EndsWith(".json", StringComparison.Ordinal);
        return parts.Length == 5 && parts[0] == "snapshots" && parts[1] == season && parts[2] == "teams" &&
               parts[3] == teamId && IsSafeId(teamId) && parts[4].EndsWith(".json", StringComparison.Ordinal);
    }

    private static void ValidateCategories(PlayerRecord player, IReadOnlyDictionary<string, string[]> allowedBySeason,
        IReadOnlyDictionary<string, string[]> legacyBySeason)
    {
        var seen = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var category in player.RegistrationCategories ?? [])
        {
            var isAllowed = allowedBySeason.TryGetValue(category.Season, out var allowed) && allowed.Contains(category.Category, StringComparer.Ordinal);
            var isLegacyConflict = category.VerificationStatus == "conflict" && legacyBySeason.TryGetValue(category.Season, out var legacy) &&
                                  legacy.Contains(category.Category, StringComparer.Ordinal);
            if (!IsSeason(category.Season) || (!isAllowed && !isLegacyConflict) ||
                category.VerificationStatus is not ("official" or "secondary" or "unverified" or "conflict"))
                throw new InvalidDataException($"Player {player.PlayerId} has an invalid registration category.");
            var identity = category.Season + "\0" + category.Category;
            if (seen.TryGetValue(identity, out var priorStatus) && priorStatus != category.VerificationStatus)
                throw new InvalidDataException($"Player {player.PlayerId} has conflicting duplicate category verification states.");
            seen[identity] = category.VerificationStatus;
            if ((category.VerificationStatus is "official" or "secondary") && (category.Sources?.Count ?? 0) == 0)
                throw new InvalidDataException($"Player {player.PlayerId} has a confirmed category without a supporting source.");
            foreach (var source in category.Sources ?? [])
                if (!Uri.TryCreate(source.Url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps ||
                    string.IsNullOrWhiteSpace(source.Publisher) || source.Fields is null || source.Fields.Count == 0 ||
                    source.Fields.Any(string.IsNullOrWhiteSpace) ||
                    (source.CheckedOn is { } checkedOn && checkedOn > DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1))) ||
                    (category.VerificationStatus is "official" or "secondary" && !source.Fields.Contains("registrationCategories", StringComparer.Ordinal)))
                    throw new InvalidDataException($"Player {player.PlayerId} has an invalid registration category source.");
            if (category.ValidFrom is { } from && category.ValidTo is { } to && to < from)
                throw new InvalidDataException($"Player {player.PlayerId} has a reversed category validity period.");
        }
    }

    private static void ValidateSources(PlayerRecord player)
    {
        if (player.Sources is null || player.Sources.Count == 0)
            throw new InvalidDataException($"Player {player.PlayerId} has no source metadata.");
        foreach (var source in player.Sources)
        {
            if (source is null || string.IsNullOrWhiteSpace(source.Publisher) ||
                !Uri.TryCreate(source.Url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps ||
                source.Fields is null || source.Fields.Count == 0)
                throw new InvalidDataException($"Player {player.PlayerId} has invalid source metadata.");
        }
    }

    private static void ValidatePlayerShape(JsonElement player)
    {
        if (player.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException("A player data shard contains a non-object player.");
        foreach (var required in new[] { "playerId", "currentTeamId", "currentTeamName", "division", "lifecycleStatus", "registrationCategories", "sources" })
            if (!player.TryGetProperty(required, out _))
                throw new InvalidDataException($"A player data record is missing {required}.");
        if (GetString(player, "playerId").Length is < 1 or > 160 ||
            !System.Text.RegularExpressions.Regex.IsMatch(GetString(player, "lifecycleStatus"), "^[a-z][a-z0-9-]{0,31}$") ||
            player.GetProperty("registrationCategories").ValueKind != JsonValueKind.Array ||
            player.GetProperty("sources").ValueKind != JsonValueKind.Array)
            throw new InvalidDataException("A player data record has an invalid shape.");

        var leagueOnePlayerId = GetString(player, "leagueOnePlayerId");
        if (player.TryGetProperty("leagueOnePlayerId", out var canonicalId) && canonicalId.ValueKind != JsonValueKind.String)
            throw new InvalidDataException("A player data record has an invalid leagueOnePlayerId.");
        if (player.TryGetProperty("externalIds", out var externalIds))
        {
            if (externalIds.ValueKind != JsonValueKind.Object ||
                externalIds.EnumerateObject().Any(property => property.Value.ValueKind != JsonValueKind.String))
                throw new InvalidDataException("A player data record has invalid externalIds.");
            var externalLeagueOneId = externalIds.TryGetProperty("leagueone", out var leagueOneId)
                ? leagueOneId.GetString() ?? ""
                : "";
            if (!string.Equals(leagueOnePlayerId, externalLeagueOneId, StringComparison.Ordinal))
                throw new InvalidDataException("externalIds.leagueone disagrees with leagueOnePlayerId.");
        }
        else if (!string.IsNullOrEmpty(leagueOnePlayerId))
        {
            throw new InvalidDataException("externalIds.leagueone is missing for leagueOnePlayerId.");
        }
    }

    private static bool IsSafeId(string value) => System.Text.RegularExpressions.Regex.IsMatch(value, "^[A-Za-z0-9_-]{1,64}$");
    private static bool IsSeason(string value)
    {
        if (!System.Text.RegularExpressions.Regex.IsMatch(value, "^\\d{4}-(?:\\d{2})$")) return false;
        return int.TryParse(value.AsSpan(0, 4), out var start) && int.TryParse(value.AsSpan(5, 2), out var end) && end == (start + 1) % 100;
    }
    private static string Sha256(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    private static string DecodeUtf8(byte[] bytes)
    {
        try { return new UTF8Encoding(false, true).GetString(bytes); }
        catch (DecoderFallbackException ex) { throw new InvalidDataException("Player data is not valid UTF-8.", ex); }
    }
    private static string GetString(JsonElement element, string name)
        => element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? "" : "";
    private static string? GetNullableString(JsonElement element, string name)
        => element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(name, out var value) || value.ValueKind == JsonValueKind.Null ? null : value.ValueKind == JsonValueKind.String ? value.GetString() : "";
    private static int GetInt(JsonElement element, string name)
    {
        if (element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) &&
            value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number)) return number;
        throw new InvalidDataException($"Player data manifest field '{name}' must be a 32-bit integer.");
    }

    private static string GetRequiredString(JsonElement element)
        => element.ValueKind == JsonValueKind.String ? element.GetString() ?? "" :
            throw new InvalidDataException("A player data manifest category code must be a string.");

    private sealed record CacheEnvelope(string ManifestJson, string CatalogJson, string ManifestSha256 = "", string CatalogSha256 = "")
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public PlayerCatalogDocument Catalog { get; init; } = null!;
    }
    private sealed class ShardCacheBudget(HashSet<string> protectedHashes, long totalBytes, long protectedBytes)
    {
        public HashSet<string> ProtectedHashes { get; } = protectedHashes;
        public long TotalBytes { get; set; } = totalBytes;
        public long ProtectedBytes { get; } = protectedBytes;
    }
    private sealed record TeamDefinition(string TeamId, string Name, string Division);
    private sealed record ShardDescriptor(string Path, string? TeamId, string Sha256, int ByteLength, int PlayerCount);
    private sealed record CatalogManifest(string Season, int Revision, string UpdatedAtUtc,
        List<TeamDefinition> Teams, Dictionary<string, string[]> CategoryDefinitions, Dictionary<string, string[]> LegacyCategoryCodes,
        List<ShardDescriptor> Shards, int PlayerCount, int ActivePlayerCount, int ArchivePlayerCount);
}

public sealed class PlayerCatalogDistributionUnavailableException(string message, Exception innerException)
    : HttpRequestException(message, innerException, System.Net.HttpStatusCode.NotFound);
