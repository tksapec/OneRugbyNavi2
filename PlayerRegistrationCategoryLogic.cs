namespace OneRugbyNavi2;

public sealed record RegistrationCategoryResolution(string? Category, string VerificationStatus, IReadOnlyList<PlayerRegistrationCategory> Records)
{
    public string DisplayLabel => VerificationStatus switch
    {
        "missing" => "カテゴリ未確認",
        "conflict" => "カテゴリ競合",
        "official" => $"カテゴリ{Category}（公式確認）",
        "secondary" => $"カテゴリ{Category}（二次資料）",
        _ => $"カテゴリ{Category}（未確認）"
    };
}

public sealed record RegistrationCategoryCounts(int ActivePlayers, IReadOnlyDictionary<string, int> ByCategory, int Unverified, int Conflicts);

public static class PlayerRegistrationCategoryLogic
{
    public static RegistrationCategoryResolution Resolve(PlayerRecord player, string season, DateOnly? asOf = null)
    {
        ArgumentNullException.ThrowIfNull(player);
        asOf ??= DateOnly.FromDateTime(DateTime.UtcNow.AddHours(9));
        var records = (player.RegistrationCategories ?? []).Where(row => row is not null && row.Season == season).ToArray();
        if (records.Length == 0) return new RegistrationCategoryResolution(null, "missing", records);
        var applicable = records.Where(row => (!row.ValidFrom.HasValue || !asOf.HasValue || row.ValidFrom <= asOf) &&
                                                (!row.ValidTo.HasValue || !asOf.HasValue || row.ValidTo >= asOf)).ToArray();
        if (applicable.Length == 0) return new RegistrationCategoryResolution(null, "missing", records);
        if (string.Compare(season, "2026-27", StringComparison.Ordinal) >= 0 && applicable.Any(row => row.Category == "A"))
            return new RegistrationCategoryResolution(null, "conflict", applicable);
        if (applicable.Select(row => row.Category).Distinct(StringComparer.Ordinal).Count() > 1)
            return new RegistrationCategoryResolution(null, "conflict", applicable);
        var category = applicable[0].Category;
        var verification = applicable.Any(row => row.VerificationStatus == "conflict") ? "conflict" :
            applicable.Any(row => row.VerificationStatus == "official") ? "official" :
            applicable.Any(row => row.VerificationStatus == "secondary") ? "secondary" : "unverified";
        return verification == "conflict"
            ? new RegistrationCategoryResolution(null, verification, applicable)
            : new RegistrationCategoryResolution(category, verification, applicable);
    }

    public static bool Matches(PlayerRecord player, string season, string categoryFilter)
    {
        var resolution = Resolve(player, season);
        return categoryFilter switch
        {
            "unverified" => resolution.VerificationStatus is "missing" or "unverified" or "conflict",
            "conflict" => resolution.VerificationStatus == "conflict",
            _ => resolution.Category == categoryFilter
        };
    }

    public static RegistrationCategoryCounts Count(IEnumerable<PlayerRecord> players, string season)
    {
        var active = players.Where(player => player.LifecycleStatus == "active").ToArray();
        var byCategory = new Dictionary<string, int>(StringComparer.Ordinal);
        var unverified = 0;
        var conflicts = 0;
        foreach (var player in active)
        {
            var resolution = Resolve(player, season);
            if (resolution.VerificationStatus == "conflict") { conflicts++; continue; }
            if (resolution.VerificationStatus is "missing" or "unverified") { unverified++; continue; }
            if (resolution.Category is { } category)
                byCategory[category] = byCategory.GetValueOrDefault(category) + 1;
        }
        return new RegistrationCategoryCounts(active.Length, byCategory, unverified, conflicts);
    }
}
