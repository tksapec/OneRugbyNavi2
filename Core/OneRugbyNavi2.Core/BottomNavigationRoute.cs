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
}
