namespace OneRugbyNavi2;

public sealed record RegistrationCategoryResolution(string? Category, string VerificationStatus,
    IReadOnlyList<PlayerRegistrationCategory> Records, bool IsLegacy = false)
{
    public string DisplayLabel => IsLegacy ? "旧区分（要確認）" : VerificationStatus switch
    {
        "missing" => "カテゴリ未確認",
        "unknown" => "未知のカテゴリ（要確認）",
        "conflict" => "カテゴリ競合",
        "official" => $"カテゴリ{Category}（公式確認）",
        "secondary" => $"カテゴリ{Category}（二次資料）",
        _ => $"カテゴリ{Category}（未確認）"
    };
}

public sealed record RegistrationCategoryCounts(int ActivePlayers, IReadOnlyDictionary<string, int> ByCategory,
    int Unverified, int Conflicts, int Legacy = 0, int Unknown = 0);

public static class PlayerRegistrationCategoryLogic
{
    public static RegistrationCategoryResolution Resolve(PlayerRecord player, string season, DateOnly? asOf = null)
        => ResolveCore(player, season, null, null, asOf);

    public static RegistrationCategoryResolution Resolve(PlayerRecord player, PlayerCatalogDocument catalog,
        string season, DateOnly? asOf = null)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        catalog.CategoryDefinitions.TryGetValue(season, out var allowed);
        catalog.LegacyCategoryCodes.TryGetValue(season, out var legacy);
        return ResolveCore(player, season, allowed, legacy, asOf);
    }

    private static RegistrationCategoryResolution ResolveCore(PlayerRecord player, string season,
        IReadOnlyCollection<string>? allowed, IReadOnlyCollection<string>? legacy, DateOnly? asOf)
    {
        ArgumentNullException.ThrowIfNull(player);
        var facts = (player.RegistrationCategories ?? []).Where(row => row is not null && row.Season == season).ToArray();
        var today = asOf ?? DateOnly.FromDateTime(ScheduleSemantics.ToJapanWallTime(DateTimeOffset.UtcNow));
        var result = RegistrationCategoryRules.Resolve(facts.Select(row =>
            new RegistrationCategoryFact(row.Category, row.VerificationStatus, row.ValidFrom, row.ValidTo)).ToArray(),
            allowed, legacy, today);
        var records = result.FactIndexes.Select(index => facts[index]).ToArray();
        return new RegistrationCategoryResolution(result.Category, result.Status, records, result.IsLegacy);
    }

    public static bool Matches(PlayerRecord player, string season, string categoryFilter)
        => Matches(Resolve(player, season), categoryFilter);

    public static bool Matches(PlayerRecord player, PlayerCatalogDocument catalog, string season, string categoryFilter)
        => Matches(Resolve(player, catalog, season), categoryFilter);

    private static bool Matches(RegistrationCategoryResolution resolution, string categoryFilter)
        => categoryFilter switch
        {
            "unverified" => resolution.VerificationStatus is "missing" or "unverified",
            "conflict" => resolution.VerificationStatus == "conflict" && !resolution.IsLegacy,
            "legacy" => resolution.IsLegacy,
            "unknown" => resolution.VerificationStatus == "unknown",
            _ => (resolution.VerificationStatus is "official" or "secondary") && resolution.Category == categoryFilter
        };

    public static RegistrationCategoryCounts Count(IEnumerable<PlayerRecord> players, string season)
        => CountCore(players, player => Resolve(player, season));

    public static RegistrationCategoryCounts Count(IEnumerable<PlayerRecord> players, PlayerCatalogDocument catalog, string season)
        => CountCore(players, player => Resolve(player, catalog, season));

    private static RegistrationCategoryCounts CountCore(IEnumerable<PlayerRecord> players,
        Func<PlayerRecord, RegistrationCategoryResolution> resolve)
    {
        var active = players.Where(player => player.LifecycleStatus == "active").ToArray();
        var byCategory = new Dictionary<string, int>(StringComparer.Ordinal);
        var unverified = 0;
        var conflicts = 0;
        var legacy = 0;
        var unknown = 0;
        foreach (var player in active)
        {
            var resolution = resolve(player);
            if (resolution.IsLegacy) { legacy++; continue; }
            if (resolution.VerificationStatus == "conflict") { conflicts++; continue; }
            if (resolution.VerificationStatus == "unknown") { unknown++; continue; }
            if (resolution.VerificationStatus is "missing" or "unverified") { unverified++; continue; }
            if (resolution.Category is { } category)
                byCategory[category] = byCategory.GetValueOrDefault(category) + 1;
        }
        return new RegistrationCategoryCounts(active.Length, byCategory, unverified, conflicts, legacy, unknown);
    }
}
