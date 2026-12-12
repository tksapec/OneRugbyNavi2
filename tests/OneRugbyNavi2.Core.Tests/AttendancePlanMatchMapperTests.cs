using OneRugbyNavi2.Infrastructure;
using Xunit;

namespace OneRugbyNavi2.Core.Tests;

public sealed class AttendancePlanMatchMapperTests
{
    [Fact]
    public void ToMatch_uses_bundled_current_logos_and_badges_for_the_saved_division2_fixture()
    {
        var plan = CreatePlan("2026", "マツダスカイアクティブズ広島", "川越狭山セコムラガッツ");

        var match = AttendancePlanMatchMapper.ToMatch(plan);

        Assert.Equal("2026", match.SeasonKey);
        Assert.Equal(2026, match.SeasonStartYear);
        Assert.Equal(plan.HomeTeam, match.HomeTeam);
        Assert.Equal(plan.AwayTeam, match.AwayTeam);
        Assert.Equal(plan.MatchDate, match.MatchDate);
        Assert.Equal(plan.Kickoff, match.KickoffTime);
        Assert.Equal(plan.Venue, match.VenueDisplayName);
        Assert.Equal(plan.OfficialMatchId, match.MatchId);
        Assert.Equal(plan.MatchCode, match.MatchCode);
        Assert.Equal(plan.MatchStatus, match.MatchStatus);
        Assert.Equal("mazda_skyactivs_hiroshima_2026.png", match.HomeLogoPath);
        Assert.Equal("kawagoe_sayama_secom_rugguts_2026.png", match.AwayLogoPath);
        Assert.Equal(TeamLogoCatalog.GetBadgeText(plan.HomeTeam), match.HomeBadgeText);
        Assert.Equal(TeamLogoCatalog.GetBadgeText(plan.AwayTeam), match.AwayBadgeText);
    }

    [Fact]
    public void ToMatch_passes_saved_names_and_season_to_the_injected_logo_resolver()
    {
        var plan = CreatePlan("2025", "NECグリーンロケッツ東葛", "Unknown Club");
        var calls = new List<(string TeamName, int SeasonStartYear)>();

        var match = AttendancePlanMatchMapper.ToMatch(plan, (team, season) =>
        {
            calls.Add((team, season));
            return $"cache/{season}/{team}.png";
        }, areScoresHidden: true);

        Assert.Equal(new[] { (plan.HomeTeam, 2025), (plan.AwayTeam, 2025) }, calls);
        Assert.Equal($"cache/2025/{plan.HomeTeam}.png", match.HomeLogoPath);
        Assert.Equal($"cache/2025/{plan.AwayTeam}.png", match.AwayLogoPath);
        Assert.True(match.AreScoresHidden, "The global score privacy preference should remain attached to the fixture.");
        Assert.Equal("-", match.HomeScoreText);
        Assert.Equal("-", match.AwayScoreText);
    }

    [Theory]
    [InlineData("2025", "NECグリーンロケッツ東葛", "green_rockets_tokatsu.png")]
    [InlineData("2027", "浦安D-Rocks", null)]
    public void ToMatch_keeps_season_specific_logo_rules(string season, string teamName, string? expectedLogo)
    {
        var plan = CreatePlan(season, teamName, "川越狭山セコムラガッツ");

        var match = AttendancePlanMatchMapper.ToMatch(plan);

        Assert.Equal(season, match.SeasonKey);
        Assert.Equal(int.Parse(season), match.SeasonStartYear);
        Assert.Equal(teamName, match.HomeTeam);
        Assert.Equal("川越狭山セコムラガッツ", match.AwayTeam);
        Assert.Equal(expectedLogo, match.HomeLogoPath);
        Assert.Equal(TeamLogoCatalog.GetBadgeText(teamName), match.HomeBadgeText);
    }

    [Fact]
    public void ToMatch_does_not_guess_a_logo_for_an_unknown_team_and_keeps_a_badge()
    {
        var plan = CreatePlan("2026", "架空ラグビークラブ", "別の架空クラブ");

        var match = AttendancePlanMatchMapper.ToMatch(plan);

        Assert.Null(match.HomeLogoPath);
        Assert.Null(match.AwayLogoPath);
        Assert.Equal(TeamLogoCatalog.GetBadgeText(plan.HomeTeam), match.HomeBadgeText);
        Assert.Equal(TeamLogoCatalog.GetBadgeText(plan.AwayTeam), match.AwayBadgeText);
        Assert.NotEqual("?", match.HomeBadgeText);
        Assert.NotEqual("?", match.AwayBadgeText);
    }

    [Fact]
    public void Schedule_conversion_uses_the_same_injected_logo_resolver()
    {
        var scheduleItem = new ScheduleFetcher.Item
        {
            SeasonKey = "2026", SeasonLabel = "2026-27", SeasonStartYear = 2026,
            CategoryCode = "D2", Division = "Division 2", Date = "2026/12/12", Kickoff = "13:00",
            Home = "マツダスカイアクティブズ広島", Away = "川越狭山セコムラガッツ"
        };

        var match = ScheduleViewModel.ToMatch(scheduleItem, (team, season) => $"cache/{season}/{team}.png");

        Assert.Equal("cache/2026/マツダスカイアクティブズ広島.png", match.HomeLogoPath);
        Assert.Equal("cache/2026/川越狭山セコムラガッツ.png", match.AwayLogoPath);
    }

    private static AttendancePlan CreatePlan(string season, string homeTeam, string awayTeam)
    {
        const string category = "D2";
        const string matchId = "fixture-2026-d20103";
        const string matchCode = "2026D20103";
        var now = DateTimeOffset.UtcNow;
        return new AttendancePlan(
            AttendancePlanIdentity.Create(season, category, matchId, matchCode, "2026/12/12", "13:00", homeTeam, awayTeam),
            season, $"{season}-{(int.Parse(season) + 1) % 100:00}", category, matchId, matchCode,
            homeTeam, awayTeam, "2026/12/12", "13:00", "Balcom BMW Stadium", "試合前",
            null, null, null, null, null, "L09 seat", "L09 note", true, true, now, now);
    }
}
