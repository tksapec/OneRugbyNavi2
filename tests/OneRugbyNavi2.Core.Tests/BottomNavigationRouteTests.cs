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

    [Fact]
    public void Team_players_route_preserves_escaped_team_id_season_and_display_name()
    {
        Assert.Equal("//PlayersPage?teamId=team%20%26%20123&season=2026&teamName=%E6%B5%A6%E5%AE%89%20D-Rocks%20%26%20Friends",
            BottomNavigationRoute.RouteForPlayersTeam("team & 123", "2026", "浦安 D-Rocks & Friends"));
    }

    [Theory]
    [InlineData("MatchDetailPage", "//HomePage", "//HomePage")]
    [InlineData("MatchDetailPage", "//SchedulePage", "//SchedulePage")]
    [InlineData("MatchDetailPage", "//TeamListPage", "//TeamListPage")]
    [InlineData("MatchDetailPage", "//PlayersPage", "//PlayersPage")]
    [InlineData("MatchDetailPage", "//MorePage", "//MorePage")]
    [InlineData("AttendancePlanPage", "//HomePage", null)]
    [InlineData("AttendancePlanPage", "//SchedulePage", null)]
    [InlineData("AttendancePlanPage", "//TeamListPage", null)]
    [InlineData("AttendancePlanPage", "//PlayersPage", null)]
    [InlineData("AttendancePlanPage", "//MorePage", "//MorePage")]
    [InlineData("InfoPage", "//HomePage", null)]
    [InlineData("RankingPage", "//HomePage", null)]
    [InlineData("InfoPage", "//SchedulePage", null)]
    [InlineData("RankingPage", "//SchedulePage", null)]
    [InlineData("MatchDetailPage", "//AttendancePlanPage", null)]
    [InlineData("HomePage", "//AttendancePlanPage", null)]
    [InlineData("MorePage", "//AttendancePlanPage", null)]
    [InlineData("MatchDetailPage", "//SchedulePage/FilterPage", null)]
    public void Child_pages_reset_only_to_a_selected_tab_root(string currentPage, string targetRoute, string? expected)
    {
        Assert.Equal(expected, BottomNavigationRoute.GetTabRootForTabSelection(currentPage, targetRoute));
    }

    [Theory]
    [InlineData("HomePage")]
    [InlineData("MainPage")]
    [InlineData("TeamListPage")]
    [InlineData("PlayersPage")]
    [InlineData("AttendancePlanPage")]
    [InlineData("RankingPage")]
    [InlineData("InfoPage")]
    public void Selecting_more_from_another_tab_returns_to_more_root_even_if_its_child_stack_is_retained(string currentPage)
    {
        Assert.Equal("//MorePage", BottomNavigationRoute.GetTabRootForTabSelection(currentPage, "//MorePage"));
    }

    [Theory]
    [InlineData("AttendancePlanPage", "//HomePage")]
    [InlineData("AttendancePlanPage", "//SchedulePage")]
    [InlineData("AttendancePlanPage", "//TeamListPage")]
    [InlineData("AttendancePlanPage", "//PlayersPage")]
    [InlineData("InfoPage", "//HomePage")]
    [InlineData("RankingPage", "//SchedulePage")]
    public void Leaving_more_child_pages_preserves_destination_tab_history(string currentPage, string targetRoute)
    {
        Assert.Null(BottomNavigationRoute.GetTabRootForTabSelection(currentPage, targetRoute));
    }

    [Fact]
    public void Same_tab_more_selection_from_more_root_does_not_start_another_root_navigation()
    {
        Assert.Null(BottomNavigationRoute.GetTabRootForTabSelection("MorePage", "//MorePage"));
    }
}
