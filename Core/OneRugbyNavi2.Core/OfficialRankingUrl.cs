namespace OneRugbyNavi2;

public static class OfficialRankingUrl
{
    public static bool IsAllowedNavigation(string? url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps ||
            !uri.IsDefaultPort || !string.IsNullOrEmpty(uri.UserInfo)) return false;
        return uri.Host.Equals("league-one.jp", StringComparison.OrdinalIgnoreCase) ||
               uri.Host.EndsWith(".league-one.jp", StringComparison.OrdinalIgnoreCase);
    }

    public static string ForSeason(int seasonStartYear)
    {
        if (seasonStartYear < 2000 || seasonStartYear > 2098)
        {
            throw new ArgumentOutOfRangeException(nameof(seasonStartYear));
        }

        return $"https://league-one.jp/ranking/?year={seasonStartYear}";
    }
}
