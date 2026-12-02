namespace OneRugbyNavi2;

public static class TeamLogoSourceUrl
{
    private static readonly HashSet<string> AllowedHosts = new(StringComparer.OrdinalIgnoreCase)
    {
        "league-one.s3.ap-northeast-1.amazonaws.com",
        "league-one.s3-ap-northeast-1.amazonaws.com"
    };

    public static bool TryCreateUri(string? value, out Uri uri)
    {
        uri = null!;
        if (!Uri.TryCreate(value, UriKind.Absolute, out var parsed) ||
            parsed.Scheme != Uri.UriSchemeHttps || !parsed.IsDefaultPort ||
            !string.IsNullOrEmpty(parsed.UserInfo) || !AllowedHosts.Contains(parsed.Host))
            return false;

        uri = parsed;
        return true;
    }
}
