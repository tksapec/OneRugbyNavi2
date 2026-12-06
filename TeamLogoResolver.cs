namespace OneRugbyNavi2;

/// <summary>Bridges pure team logo selection with the app's downloaded image cache.</summary>
public static class TeamLogoResolver
{
    public static string? GetLogoPath(string? teamName, int seasonStartYear = 0)
    {
        if (seasonStartYear == 2026 && !string.IsNullOrWhiteSpace(teamName) &&
            TeamLogoCatalog.TryGetCurrentLeagueOneTeamId(teamName, out var teamId))
        {
            var cached = ImageAssetCache.GetCachedPath(teamId);
            if (!string.IsNullOrWhiteSpace(cached)) return cached;
        }

        return TeamLogoCatalog.GetLogoPath(teamName, seasonStartYear);
    }

    internal static string? GetBundledLogoPath(string? teamName, int seasonStartYear)
        => TeamLogoCatalog.GetLogoPath(teamName, seasonStartYear);

    public static string GetBadgeText(string? teamName)
        => TeamLogoCatalog.GetBadgeText(teamName);
}
