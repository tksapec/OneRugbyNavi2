using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace OneRugbyNavi2;

/// <summary>Fetches and atomically activates a complete, immutable v2 player-data generation.</summary>
public sealed class PlayerCatalogDistributionService
{
    private const int MaximumManifestBytes = 128 * 1024;
    private const int MaximumShardBytes = 512 * 1024;
    private const int MaximumTotalBytes = 16 * 1024 * 1024;
    private const int MaximumPlayers = 20_000;
    private const string CacheEnvelopeName = "player-data-v2-current.json";
    private static readonly Uri RawBase = new("https://raw.githubusercontent.com/tksapec/OneRugbyNavi2/player-data/player-data/");
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true,
        MaxDepth = 32
    };

    public static Uri DefaultManifestUri { get; } = new(RawBase, "manifest.json");

    private readonly HttpClient _httpClient;
    private readonly string _cacheDirectory;

    public PlayerCatalogDistributionService(HttpClient httpClient, string cacheDirectory)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        ArgumentException.ThrowIfNullOrWhiteSpace(cacheDirectory);
        _cacheDirectory = Path.GetFullPath(cacheDirectory);
    }

    public async Task<PlayerCatalogUpdateResult> UpdateAsync(CancellationToken cancellationToken = default)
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
                return new PlayerCatalogUpdateResult(cached.Catalog, DateTimeOffset.UtcNow, false);
            }
        }

        var allPlayers = new List<PlayerRecord>();
        var seenIds = new HashSet<string>(StringComparer.Ordinal);
        var seenLeagueOneIds = new HashSet<string>(StringComparer.Ordinal);
        var teamDefinitions = manifest.Teams.ToDictionary(team => team.TeamId, StringComparer.Ordinal);
        var activeShardCount = 0;
        var archivedShardCount = 0;
        var allBytes = 0;
        foreach (var shard in manifest.Shards)
        {
            timeout.Token.ThrowIfCancellationRequested();
            var bytes = await LoadOrFetchShardAsync(shard, timeout.Token).ConfigureAwait(false);
            allBytes = checked(allBytes + bytes.Length);
            if (allBytes > MaximumTotalBytes)
                throw new InvalidDataException("The player data generation exceeds the allowed total size.");
            if (bytes.Length != shard.ByteLength || !string.Equals(Sha256(bytes), shard.Sha256, StringComparison.Ordinal))
                throw new InvalidDataException($"Player data shard integrity check failed: {shard.Path}");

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
        }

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
            Players = allPlayers
        };
        var catalogJson = JsonSerializer.Serialize(catalog, JsonOptions);
        if (!PlayerCatalogParser.TryParse(catalogJson, out var parsedCatalog, out var errors, allowSafeUnknownCategories: true))
            throw new InvalidDataException(string.Join(Environment.NewLine, errors));

        var envelope = JsonSerializer.Serialize(new CacheEnvelope(manifestJson, catalogJson), JsonOptions);
        Directory.CreateDirectory(_cacheDirectory);
        await PlayerCatalogCache.SaveAtomicallyAsync(Path.Combine(_cacheDirectory, CacheEnvelopeName), envelope, timeout.Token)
            .ConfigureAwait(false);
        return new PlayerCatalogUpdateResult(parsedCatalog, DateTimeOffset.UtcNow, true);
    }

    public async Task<PlayerCatalogDocument?> LoadCachedAsync(CancellationToken cancellationToken = default)
        => (await LoadEnvelopeAsync(cancellationToken).ConfigureAwait(false))?.Catalog;

    public static async Task<PlayerCatalogDocument?> LoadCachedCatalogAsync(string cacheDirectory, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cacheDirectory);
        var path = Path.Combine(Path.GetFullPath(cacheDirectory), CacheEnvelopeName);
        try
        {
            if (!File.Exists(path)) return null;
            var json = await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
            var envelope = JsonSerializer.Deserialize<CacheEnvelope>(json, JsonOptions);
            if (envelope is null) return null;
            var manifest = ParseManifest(envelope.ManifestJson);
            if (!PlayerCatalogParser.TryParse(envelope.CatalogJson, out var catalog, out _, allowSafeUnknownCategories: true) ||
                catalog.DistributionFormatVersion != 2 || catalog.DistributionRevision != manifest.Revision ||
                catalog.Season != manifest.Season || catalog.Players.Count != manifest.PlayerCount) return null;
            return catalog;
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
        catch (JsonException) { return null; }
        catch (InvalidDataException) { return null; }
        catch (FormatException) { return null; }
    }

    private async Task<byte[]> LoadOrFetchShardAsync(ShardDescriptor shard, CancellationToken cancellationToken)
    {
        var shardDirectory = Path.Combine(_cacheDirectory, "shards");
        var cachedPath = Path.Combine(shardDirectory, shard.Sha256 + ".json");
        try
        {
            if (File.Exists(cachedPath))
            {
                var cachedBytes = await File.ReadAllBytesAsync(cachedPath, cancellationToken).ConfigureAwait(false);
                if (cachedBytes.Length == shard.ByteLength && Sha256(cachedBytes) == shard.Sha256)
                    return cachedBytes;
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }

        var relative = string.Join('/', shard.Path.Split('/').Select(Uri.EscapeDataString));
        var bytes = await FetchAsync(new Uri(RawBase, relative), MaximumShardBytes, cancellationToken).ConfigureAwait(false);
        if (bytes.Length != shard.ByteLength || Sha256(bytes) != shard.Sha256)
            throw new InvalidDataException($"Player data shard integrity check failed: {shard.Path}");
        Directory.CreateDirectory(shardDirectory);
        await PlayerCatalogCache.SaveAtomicallyAsync(cachedPath, DecodeUtf8(bytes), cancellationToken).ConfigureAwait(false);
        return bytes;
    }

    private async Task<CacheEnvelope?> LoadEnvelopeAsync(CancellationToken cancellationToken)
    {
        var path = Path.Combine(_cacheDirectory, CacheEnvelopeName);
        try
        {
            if (!File.Exists(path)) return null;
            var json = await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
            var envelope = JsonSerializer.Deserialize<CacheEnvelope>(json, JsonOptions);
            if (envelope is null) return null;
            var manifest = ParseManifest(envelope.ManifestJson);
            if (!PlayerCatalogParser.TryParse(envelope.CatalogJson, out var catalog, out _, allowSafeUnknownCategories: true)) return null;
            if (catalog.DistributionFormatVersion != 2 || catalog.DistributionRevision != manifest.Revision ||
                catalog.Season != manifest.Season || catalog.Players.Count != manifest.PlayerCount) return null;
            return envelope with { Catalog = catalog };
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
        catch (JsonException) { return null; }
        catch (InvalidDataException) { return null; }
        catch (FormatException) { return null; }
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
            var categoryCodes = definition.Value.EnumerateArray().Select(value => value.GetString() ?? "").ToArray();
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
                var codes = definition.Value.EnumerateArray().Select(value => value.GetString() ?? "").ToArray();
                if (codes.Any(code => !System.Text.RegularExpressions.Regex.IsMatch(code, "^[A-Z0-9-]{1,24}$")) ||
                    codes.Distinct(StringComparer.Ordinal).Count() != codes.Length)
                    throw new InvalidDataException("Invalid legacy category definitions.");
                legacyDefinitions.Add(definition.Name, codes);
            }
        }

        var shards = new List<ShardDescriptor>();
        var paths = new HashSet<string>(StringComparer.Ordinal);
        var teamShardIds = new HashSet<string>(StringComparer.Ordinal);
        var totalCount = 0;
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
        foreach (var category in player.RegistrationCategories ?? [])
        {
            var isAllowed = allowedBySeason.TryGetValue(category.Season, out var allowed) && allowed.Contains(category.Category, StringComparer.Ordinal);
            var isLegacyConflict = category.VerificationStatus == "conflict" && legacyBySeason.TryGetValue(category.Season, out var legacy) &&
                                  legacy.Contains(category.Category, StringComparer.Ordinal);
            if (!IsSeason(category.Season) || (!isAllowed && !isLegacyConflict) ||
                category.VerificationStatus is not ("official" or "secondary" or "unverified" or "conflict"))
                throw new InvalidDataException($"Player {player.PlayerId} has an invalid registration category.");
            if ((category.VerificationStatus is "official" or "secondary") && (category.Sources?.Count ?? 0) == 0)
                throw new InvalidDataException($"Player {player.PlayerId} has a confirmed category without a supporting source.");
            foreach (var source in category.Sources ?? [])
                if (!Uri.TryCreate(source.Url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps ||
                    string.IsNullOrWhiteSpace(source.Publisher) || source.Fields is null || source.Fields.Count == 0)
                    throw new InvalidDataException($"Player {player.PlayerId} has an invalid registration category source.");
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
    }

    private static bool IsSafeId(string value) => System.Text.RegularExpressions.Regex.IsMatch(value, "^[A-Za-z0-9_-]{1,64}$");
    private static bool IsSeason(string value) => System.Text.RegularExpressions.Regex.IsMatch(value, "^\\d{4}-(?:\\d{2})$");
    private static string Sha256(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    private static string DecodeUtf8(byte[] bytes)
    {
        try { return new UTF8Encoding(false, true).GetString(bytes); }
        catch (DecoderFallbackException ex) { throw new InvalidDataException("Player data is not valid UTF-8.", ex); }
    }
    private static string GetString(JsonElement element, string name)
        => element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? "" : "";
    private static string? GetNullableString(JsonElement element, string name)
        => !element.TryGetProperty(name, out var value) || value.ValueKind == JsonValueKind.Null ? null : value.ValueKind == JsonValueKind.String ? value.GetString() : "";
    private static int GetInt(JsonElement element, string name)
        => element.TryGetProperty(name, out var value) && value.TryGetInt32(out var number) ? number : 0;

    private sealed record CacheEnvelope(string ManifestJson, string CatalogJson)
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public PlayerCatalogDocument Catalog { get; init; } = null!;
    }
    private sealed record TeamDefinition(string TeamId, string Name, string Division);
    private sealed record ShardDescriptor(string Path, string? TeamId, string Sha256, int ByteLength, int PlayerCount);
    private sealed record CatalogManifest(string Season, int Revision, string UpdatedAtUtc,
        List<TeamDefinition> Teams, Dictionary<string, string[]> CategoryDefinitions, Dictionary<string, string[]> LegacyCategoryCodes,
        List<ShardDescriptor> Shards, int PlayerCount, int ActivePlayerCount, int ArchivePlayerCount);
}

public sealed class PlayerCatalogDistributionUnavailableException(string message, Exception innerException)
    : HttpRequestException(message, innerException, System.Net.HttpStatusCode.NotFound);
