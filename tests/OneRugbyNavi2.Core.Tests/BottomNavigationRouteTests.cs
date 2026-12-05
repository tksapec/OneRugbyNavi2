using Xunit;

namespace OneRugbyNavi2.Core.Tests;

public sealed class BottomNavigationRouteTests
{
    [Theory]
    [InlineData(BottomNavigationSection.Home, "//HomePage")]
    [InlineData(BottomNavigationSection.Schedule, "//SchedulePage")]
    [InlineData(BottomNavigationSection.Teams, "//TeamListPage")]
    [InlineData(BottomNavigationSection.Players, "//PlayersPage")]
    [InlineData(BottomNavigationSection.More, "//MorePage")]
    public void RouteForReturnsSharedShellDestination(BottomNavigationSection section, string expected)
    {
        Assert.Equal(expected, BottomNavigationRoute.RouteFor(section));
    }

    [Theory]
    [InlineData("MatchDetailPage", "//HomePage", "//HomePage")]
    [InlineData("MatchDetailPage", "//SchedulePage", "//SchedulePage")]
    [InlineData("MatchDetailPage", "//TeamListPage", "//TeamListPage")]
    [InlineData("MatchDetailPage", "//PlayersPage", "//PlayersPage")]
    [InlineData("MatchDetailPage", "//MorePage", "//MorePage")]
    [InlineData("AttendancePlanPage", "//HomePage", "//HomePage")]
    [InlineData("AttendancePlanPage", "//SchedulePage", "//SchedulePage")]
    [InlineData("AttendancePlanPage", "//TeamListPage", "//TeamListPage")]
    [InlineData("AttendancePlanPage", "//PlayersPage", "//PlayersPage")]
    [InlineData("AttendancePlanPage", "//MorePage", "//MorePage")]
    [InlineData("InfoPage", "//HomePage", null)]
    [InlineData("MatchDetailPage", "//AttendancePlanPage", null)]
    [InlineData("MatchDetailPage", "//SchedulePage/FilterPage", null)]
    public void Pushed_match_pages_reset_only_to_a_selected_tab_root(string currentPage, string targetRoute, string? expected)
    {
        Assert.Equal(expected, BottomNavigationRoute.GetTabRootAfterPushedPage(currentPage, targetRoute));
    }
}
