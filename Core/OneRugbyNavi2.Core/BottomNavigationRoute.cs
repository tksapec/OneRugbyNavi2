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

    public static string? GetTabRootAfterPushedPage(string currentPageName, string targetRoute)
    {
        if (currentPageName is not ("MatchDetailPage" or "AttendancePlanPage")) return null;
        var normalizedTarget = targetRoute.Trim().TrimEnd('/');
        return Enum.GetValues<BottomNavigationSection>()
            .Select(RouteFor)
            .FirstOrDefault(route => string.Equals(route, normalizedTarget, StringComparison.OrdinalIgnoreCase));
    }
}
