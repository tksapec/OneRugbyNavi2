namespace OneRugbyNavi2;

public enum BottomNavigationSection
{
    Home,
    Schedule,
    Teams,
    Players,
    More
}

public static class BottomNavigationRoute
{
    public static string RouteFor(BottomNavigationSection section) => section switch
    {
        BottomNavigationSection.Home => "//HomePage",
        BottomNavigationSection.Schedule => "//SchedulePage",
        BottomNavigationSection.Teams => "//TeamListPage",
        BottomNavigationSection.Players => "//PlayersPage",
        BottomNavigationSection.More => "//MorePage",
        _ => throw new ArgumentOutOfRangeException(nameof(section), section, null)
    };

    public static string? GetTabRootForTabSelection(string currentPageName, string targetRoute)
    {
        var normalizedTarget = targetRoute.Trim().TrimEnd('/');
        var tabRoot = Enum.GetValues<BottomNavigationSection>()
            .Select(RouteFor)
            .FirstOrDefault(route => string.Equals(route, normalizedTarget, StringComparison.OrdinalIgnoreCase));

        if (tabRoot is null) return null;

        // Shell retains each tab's pushed pages. When switching into More from another
        // tab, explicitly return to its menu root instead of revealing its old child page.
        if (string.Equals(tabRoot, RouteFor(BottomNavigationSection.More), StringComparison.OrdinalIgnoreCase))
            return string.Equals(currentPageName, "MorePage", StringComparison.Ordinal) ? null : tabRoot;

        // Keep the existing MatchDetail/attendance normalization. Other More pages use
        // Shell's retained destination-tab stack when leaving, preserving its history.
        if (currentPageName is not ("MatchDetailPage" or "AttendancePlanPage")) return null;
        return tabRoot;
    }
}
