using System.Text.Json;

namespace OneRugbyNavi2;

public sealed class TeamCatalogFetcher
{
    private const int CacheSchemaVersion = 3;

    internal static IReadOnlyList<Uri> GetTeamIndexUris(int seasonStartYear)
        =>
        [
            new Uri($"https://league-one.jp/content/team/{seasonStartYear}"),
            new Uri($"https://league-one.jp/team/?year={seasonStartYear}")
        ];
    private static readonly TimeSpan CacheTtl = TimeSpan.FromHours(24);
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(8);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<int, SemaphoreSlim> FetchGates = new();
    private readonly HttpClient _httpClient;
    private readonly TimeSpan _requestTimeout;
    private readonly string _cacheRoot;

    public TeamCatalogFetcher(string cacheRoot)
        : this(new HttpClient { Timeout = Timeout.InfiniteTimeSpan }, cacheRoot, RequestTimeout) { }

    public TeamCatalogFetcher(HttpClient httpClient, string cacheRoot, TimeSpan? requestTimeout = null)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        ArgumentException.ThrowIfNullOrWhiteSpace(cacheRoot);
        _cacheRoot = Path.GetFullPath(cacheRoot);
        _requestTimeout = requestTimeout ?? RequestTimeout;
        if (_requestTimeout <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(requestTimeout));
    }

    public async Task<TeamIndexFetchResult> GetAsync(int seasonStartYear, CancellationToken cancellationToken = default)
        => await GetAsync(seasonStartYear, null, cancellationToken).ConfigureAwait(false);

    public async Task<TeamIndexFetchResult> GetAsync(int seasonStartYear, PlayerCatalogDocument? reviewedCatalog, CancellationToken cancellationToken = default)
    {
        var gate = FetchGates.GetOrAdd(seasonStartYear, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken);
        try
        {
            var manifestResult = TryCreateVerifiedManifestResult(seasonStartYear, reviewedCatalog);
            return manifestResult ?? await GetCoreAsync(seasonStartYear, cancellationToken);
        }
        finally
        {
            gate.Release();
        }
    }

    private static TeamIndexFetchResult? TryCreateVerifiedManifestResult(int seasonStartYear, PlayerCatalogDocument? catalog)
    {
        var verified = catalog?.VerifiedTeamCatalog;
        if (catalog is null || verified is null || catalog.DistributionFormatVersion != 2 ||
            catalog.DistributionRevision is not > 0 || catalog.DistributionRevision != verified.Revision ||
            !string.Equals(catalog.Season, verified.Season, StringComparison.Ordinal) ||
            !int.TryParse(verified.Season.AsSpan(0, Math.Min(4, verified.Season.Length)), out var manifestYear) ||
            manifestYear != seasonStartYear || verified.Teams.Count == 0)
            return null;

        var divisions = new HashSet<string>(StringComparer.Ordinal);
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var entries = new List<TeamIndexEntry>(verified.Teams.Count);
        foreach (var team in verified.Teams)
        {
            if (string.IsNullOrWhiteSpace(team.TeamId) || string.IsNullOrWhiteSpace(team.Name) ||
                team.Division is not ("DIV1" or "DIV2" or "DIV3") || !ids.Add(team.TeamId)) return null;
            divisions.Add(team.Division);
            var leagueOneUrl = $"https://league-one.jp/team/{Uri.EscapeDataString(team.TeamId)}";
            entries.Add(new TeamIndexEntry(team.TeamId, team.Name, team.Division, leagueOneUrl, "", ""));
        }
        if (!divisions.SetEquals(["DIV1", "DIV2", "DIV3"])) return null;

        var snapshot = new TeamIndexResult(SyncReadiness.Ready, seasonStartYear, entries);
        return new TeamIndexFetchResult(snapshot, false, catalog.DistributionUpdatedAtUtc ?? DateTimeOffset.MinValue,
            SourceLabel: "選手データ配信（確認済み）");
    }

    private async Task<TeamIndexFetchResult> GetCoreAsync(int seasonStartYear, CancellationToken cancellationToken)
    {
        var cachePath = GetCachePath(seasonStartYear);
        var cached = await ReadCacheAsync(cachePath, cancellationToken);
        var now = DateTimeOffset.UtcNow;
        var changedSetNeedsReview = false;
        if (IsUsableCache(cached, seasonStartYear) && now - cached!.UpdatedAt < CacheTtl)
        {
            return new TeamIndexFetchResult(cached.Snapshot, true, cached.UpdatedAt);
        }

        try
        {
            using var requestTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            requestTimeout.CancelAfter(_requestTimeout);
            var requestToken = requestTimeout.Token;
            foreach (var teamIndexUri in GetTeamIndexUris(seasonStartYear))
            {
                try
                {
                    using var response = await _httpClient.GetAsync(teamIndexUri, HttpCompletionOption.ResponseHeadersRead, requestToken);
                    response.EnsureSuccessStatusCode();
                    var mediaType = response.Content.Headers.ContentType?.MediaType;
                    if (mediaType is not null && !mediaType.Equals("text/html", StringComparison.OrdinalIgnoreCase) &&
                        !mediaType.Equals("application/xhtml+xml", StringComparison.OrdinalIgnoreCase)) continue;

                    var html = await response.Content.ReadAsStringAsync(requestToken);
                    var parsed = TeamIndexParser.Parse(html, seasonStartYear, teamIndexUri.AbsoluteUri);
                    if (!IsCompleteCatalog(parsed, seasonStartYear)) continue;
                    if (IsUsableCache(cached, seasonStartYear) && !HasSameTeamMembership(parsed, cached!.Snapshot))
                    {
                        changedSetNeedsReview = true;
                        continue;
                    }

                    if (seasonStartYear != 2026 && !IsUsableCache(cached, seasonStartYear))
                    {
                        return new TeamIndexFetchResult(parsed with { Readiness = SyncReadiness.Partial }, false, now,
                            "The season has no reviewed team manifest; the live list is shown as partial.");
                    }

                    var snapshot = new CachedTeamIndex(CacheSchemaVersion, parsed, now);
                    try { await WriteCacheAsync(cachePath, snapshot, cancellationToken); }
                    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
                    catch { /* A fresh official response is still usable when local storage fails. */ }
                    return new TeamIndexFetchResult(parsed, false, now);
                }
                catch (OperationCanceledException) when (requestToken.IsCancellationRequested)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    break;
                }
                catch
                {
                    // Try the second official index route within the same overall deadline.
                }
            }
            if (requestToken.IsCancellationRequested) cancellationToken.ThrowIfCancellationRequested();
            throw new InvalidDataException("No complete official team index was found for the requested season.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch
        {
            if (IsUsableCache(cached, seasonStartYear))
            {
                return new TeamIndexFetchResult(cached!.Snapshot, true, cached.UpdatedAt,
                    changedSetNeedsReview ? "The official team set changed; the last reviewed catalog is retained pending review." : null);
            }

            var fallback = BuildFallback(seasonStartYear);
            return new TeamIndexFetchResult(fallback, true, DateTimeOffset.MinValue);
        }
    }

    private static bool IsUsableCache(CachedTeamIndex? cached, int seasonStartYear)
        => cached is { SchemaVersion: CacheSchemaVersion } && IsValidCachedCatalog(cached.Snapshot, seasonStartYear);

    private static bool HasSameTeamMembership(TeamIndexResult current, TeamIndexResult cached)
    {
        var currentTeams = current.Teams.ToDictionary(team => team.LeagueOneTeamId, team => team.DivisionCode, StringComparer.Ordinal);
        var cachedTeams = cached.Teams.ToDictionary(team => team.LeagueOneTeamId, team => team.DivisionCode, StringComparer.Ordinal);
        return currentTeams.Count == cachedTeams.Count && currentTeams.All(pair =>
            cachedTeams.TryGetValue(pair.Key, out var division) && string.Equals(pair.Value, division, StringComparison.Ordinal));
    }

    private static bool IsCompleteCatalog(TeamIndexResult result, int seasonStartYear)
    {
        if (result.Readiness != SyncReadiness.Ready || result.DetectedSeasonStartYear != seasonStartYear || result.Teams.Count == 0)
        {
            return false;
        }

        var hasEveryDivision = new[] { "DIV1", "DIV2", "DIV3" }
            .All(division => result.Teams.Any(team => team.DivisionCode == division));
        var hasUniqueIds = result.Teams.Select(team => team.LeagueOneTeamId)
            .Distinct(StringComparer.Ordinal).Count() == result.Teams.Count;
        if (!hasEveryDivision || !hasUniqueIds) return false;

        // Keep the known current-season counts and logo checks as additional
        // protection for the live 2026 catalog, while applying a general
        // completeness check to every season.
        return seasonStartYear != 2026 ||
               result.Teams.Count == 27 &&
               result.Teams.Count(team => team.DivisionCode == "DIV1") == 12 &&
               result.Teams.Count(team => team.DivisionCode == "DIV2") == 8 &&
               result.Teams.Count(team => team.DivisionCode == "DIV3") == 7 &&
               HasOfficialLogos(result) &&
               result.Teams.All(team => TeamClubPageLink.TryCreateUri(team.OfficialTeamPageUrl, out _));
    }

    private static bool IsValidCachedCatalog(TeamIndexResult? result, int seasonStartYear)
    {
        if (result?.Teams is null || result.DetectedSeasonStartYear != seasonStartYear || result.Teams.Count == 0 ||
            result.Teams.Any(team => team is null || string.IsNullOrWhiteSpace(team.LeagueOneTeamId) ||
                                     string.IsNullOrWhiteSpace(team.TeamName) ||
                                     team.DivisionCode is not ("DIV1" or "DIV2" or "DIV3")))
        {
            return false;
        }

        if (result.Teams.Select(team => team.LeagueOneTeamId).Distinct(StringComparer.Ordinal).Count() != result.Teams.Count)
        {
            return false;
        }

        return IsCompleteCatalog(result, seasonStartYear) &&
               (seasonStartYear != 2026 || result.Teams.All(team => TeamClubPageLink.TryCreateUri(team.OfficialTeamPageUrl, out _)));
    }

    private static bool HasOfficialLogos(TeamIndexResult result)
        => result.Teams.All(team =>
            Uri.TryCreate(team.LogoUrl, UriKind.Absolute, out var logoUri) &&
            logoUri.Scheme == Uri.UriSchemeHttps &&
            (logoUri.Host.Equals("league-one.s3.ap-northeast-1.amazonaws.com", StringComparison.OrdinalIgnoreCase) ||
             logoUri.Host.Equals("league-one.s3-ap-northeast-1.amazonaws.com", StringComparison.OrdinalIgnoreCase)));

    private static TeamIndexResult BuildFallback(int seasonStartYear)
    {
        if (seasonStartYear != 2026)
        {
            return new TeamIndexResult(SyncReadiness.NotPublished, 0, Array.Empty<TeamIndexEntry>());
        }

        var teams = SeasonCatalog.Teams2026.Select(team => new TeamIndexEntry(
            team.LeagueOneTeamId,
            team.TeamName,
            team.DivisionCode,
            team.TeamUrl,
            team.LogoUrl)).ToList();
        return new TeamIndexResult(SyncReadiness.Partial, seasonStartYear, teams);
    }

    private string GetCachePath(int seasonStartYear)
        => Path.Combine(_cacheRoot, $"team-index-{seasonStartYear}.json");

    private static async Task<CachedTeamIndex?> ReadCacheAsync(string path, CancellationToken cancellationToken)
    {
        try
        {
            if (!File.Exists(path)) return null;
            await using var stream = File.OpenRead(path);
            return await JsonSerializer.DeserializeAsync<CachedTeamIndex>(stream, JsonOptions, cancellationToken);
        }
        catch
        {
            return null;
        }
    }

    private static async Task WriteCacheAsync(string path, CachedTeamIndex value, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var tempPath = path + ".tmp-" + Guid.NewGuid().ToString("N");
        try
        {
            await using (var stream = File.Create(tempPath))
            {
                await JsonSerializer.SerializeAsync(stream, value, JsonOptions, cancellationToken);
                await stream.FlushAsync(cancellationToken);
            }

            File.Move(tempPath, path, true);
        }
        finally
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
        }
    }

    private sealed record CachedTeamIndex(int SchemaVersion, TeamIndexResult Snapshot, DateTimeOffset UpdatedAt);
}
