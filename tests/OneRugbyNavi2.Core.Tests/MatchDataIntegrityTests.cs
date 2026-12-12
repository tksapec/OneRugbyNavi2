using OneRugbyNavi2;
using Xunit;

namespace OneRugbyNavi2.Core.Tests;

public class MatchDataIntegrityTests
{
    private static ScheduleFetcher.Item Fixture(int? home, int? away, string id = "123") => new()
    {
        SeasonStartYear = 2026, SeasonKey = "2026", CategoryCode = "D1", Round = "第1節", Date = "12月12日",
        Home = "Home", Away = "Away", MatchId = id, MatchInfoUrl = $"https://league-one.jp/match/{id}",
        HomeScore = home, AwayScore = away
    };

    private static ScheduleFetcher.Item WithStatus(ScheduleFetcher.Item item, string status)
    {
        item.Status = status;
        return item;
    }

    [Fact]
    public void Partial_live_score_does_not_combine_with_old_away_score()
    {
        var match = Assert.Single(ScheduleFetcher.MergeRegularSeason(new[] { Fixture(21, 14) }, new[] { Fixture(28, null) }));
        Assert.Equal(28, match.HomeScore);
        Assert.Null(match.AwayScore);
    }

    [Fact]
    public void Partial_current_score_is_not_completed_from_cache()
    {
        var match = Assert.Single(ScheduleFetcher.EnrichWithCachedResults(new[] { Fixture(28, null) }, new[] { Fixture(21, 14) }));
        Assert.Equal(28, match.HomeScore);
        Assert.Null(match.AwayScore);
    }

    [Fact]
    public void Cached_live_score_does_not_replace_explicit_finished_status_without_final_score()
    {
        var current = WithStatus(Fixture(null, null), "試合終了");
        var cachedLive = WithStatus(Fixture(24, 17), "LIVE");

        var match = Assert.Single(ScheduleFetcher.EnrichWithCachedResults(new[] { current }, new[] { cachedLive }));

        Assert.Equal("試合終了", match.Status);
        Assert.Null(match.HomeScore);
        Assert.Null(match.AwayScore);
    }

    [Fact]
    public void Live_status_does_not_restore_scores_from_finished_cache()
    {
        var live = WithStatus(Fixture(null, null), "LIVE");
        var finished = WithStatus(Fixture(28, 21), "試合終了");

        var match = Assert.Single(ScheduleFetcher.EnrichWithCachedResults(new[] { live }, new[] { finished }));

        Assert.Equal("LIVE", match.Status);
        Assert.Null(match.HomeScore);
        Assert.Null(match.AwayScore);
    }

    [Fact]
    public void Partial_failure_does_not_restore_live_scores_into_a_finished_match()
    {
        var finished = WithStatus(Fixture(null, null), "試合終了");
        var cachedLive = WithStatus(Fixture(24, 17), "LIVE");

        var match = Assert.Single(ScheduleFetcher.SelectDivisionWithCache(new[] { finished }, new[] { cachedLive }, "network error"));

        Assert.Equal("試合終了", match.Status);
        Assert.Null(match.HomeScore);
        Assert.Null(match.AwayScore);
    }

    [Fact]
    public void Partial_failure_restores_scores_only_from_a_confirmed_finished_cache()
    {
        var finished = WithStatus(Fixture(null, null), "試合終了");
        var cachedFinal = WithStatus(Fixture(24, 17), "試合終了");

        var match = Assert.Single(ScheduleFetcher.SelectDivisionWithCache(new[] { finished }, new[] { cachedFinal }, "network error"));

        Assert.Equal(24, match.HomeScore);
        Assert.Equal(17, match.AwayScore);
    }

    [Theory]
    [InlineData("中止")]
    [InlineData("延期")]
    [InlineData("順延")]
    [InlineData("取消")]
    public void Explicit_cancellation_or_postponement_overrides_score(string status)
    {
        var match = new MatchItem { MatchStatus = status, HomeScore = 21, AwayScore = 14 };
        Assert.False(match.IsCompleted);
        Assert.Equal(status, match.StatusBadgeText);
        Assert.Equal("-", match.HomeScoreText);
        Assert.Equal(status, match.ScoreText);
    }

    [Fact]
    public void Different_official_ids_are_not_merged_even_with_same_teams_and_date()
    {
        var result = ScheduleFetcher.MergeRegularSeason(new[] { Fixture(null, null, "123") }, new[] { Fixture(20, 10, "456") });
        Assert.Equal(2, result.Count);
    }

    [Fact]
    public void Missing_id_with_two_possible_matches_is_not_attached_to_first()
    {
        var unknown = Fixture(10, 7, "");
        unknown.MatchInfoUrl = "";
        var result = ScheduleFetcher.MergeRegularSeason(new[] { Fixture(null, null, "123"), Fixture(null, null, "456") }, new[] { unknown });
        Assert.Equal(3, result.Count);
        Assert.All(result.Where(item => !string.IsNullOrEmpty(item.MatchId)), item => Assert.Null(item.HomeScore));
    }

    [Fact]
    public void Partial_cached_match_is_not_completed_from_another_record()
    {
        var match = Assert.Single(ScheduleFetcher.NormalizeCachedMatches(new[] { Fixture(28, null), Fixture(21, 14) }));
        Assert.Equal(28, match.HomeScore);
        Assert.Null(match.AwayScore);
    }

    [Fact]
    public void Different_nonstandard_categories_are_not_merged()
    {
        var a = Fixture(null, null, "123");
        var b = Fixture(20, 10, "123");
        a.CategoryCode = "playoff-a";
        b.CategoryCode = "playoff-b";
        Assert.Equal(2, ScheduleFetcher.MergeRegularSeason(new[] { a }, new[] { b }).Count);
    }

    [Fact]
    public void Different_season_keys_are_not_merged_when_year_is_missing()
    {
        var a = Fixture(null, null, "123");
        var b = Fixture(20, 10, "123");
        a.SeasonStartYear = b.SeasonStartYear = 0;
        a.SeasonKey = "2025";
        b.SeasonKey = "2026";
        Assert.Equal(2, ScheduleFetcher.MergeRegularSeason(new[] { a }, new[] { b }).Count);
    }

    [Fact]
    public void Same_official_id_links_rescheduled_fixture()
    {
        var old = Fixture(null, null);
        var update = Fixture(0, 10);
        update.Date = "1月2日";
        var result = Assert.Single(ScheduleFetcher.MergeRegularSeason(new[] { old }, new[] { update }));
        Assert.Equal(0, result.HomeScore);
        Assert.Equal(10, result.AwayScore);
    }

    [Fact]
    public void Reversed_home_and_away_without_id_are_distinct()
    {
        var a = Fixture(null, null, "");
        var b = Fixture(null, null, "");
        a.MatchInfoUrl = b.MatchInfoUrl = "";
        (b.Home, b.Away) = (b.Away, b.Home);
        Assert.Equal(2, ScheduleFetcher.MergeRegularSeason(new[] { a }, new[] { b }).Count);
    }

    [Theory]
    [InlineData(0, null)]
    [InlineData(null, 0)]
    public void Partial_score_never_inherits_other_side_from_cache(int? home, int? away)
    {
        var result = Assert.Single(ScheduleFetcher.SelectDivisionWithCache(new[] { Fixture(home, away) }, new[] { Fixture(21, 14) }, "failed"));
        Assert.Equal(home, result.HomeScore);
        Assert.Equal(away, result.AwayScore);
    }

    [Theory]
    [InlineData("延期")]
    [InlineData("中止")]
    [InlineData("取消")]
    [InlineData("LIVE")]
    public void Changed_status_does_not_restore_cached_score(string status)
    {
        var current = Fixture(null, null);
        current.Status = status;
        var result = Assert.Single(ScheduleFetcher.EnrichWithCachedResults(new[] { current }, new[] { Fixture(21, 14) }));
        Assert.Null(result.HomeScore);
        Assert.Null(result.AwayScore);
    }

    [Fact]
    public void Same_external_id_does_not_override_different_teams()
    {
        var a = Fixture(null, null, "123");
        var b = Fixture(null, null, "123");
        a.MatchInfoUrl = "https://external.example/match/123";
        b.MatchInfoUrl = "https://other.example/match/123";
        b.Home = "Different";
        Assert.Equal(2, ScheduleFetcher.MergeRegularSeason(new[] { a }, new[] { b }).Count);
    }

    [Fact]
    public void Partial_new_score_does_not_inherit_old_finished_status()
    {
        var old = Fixture(21, 14);
        old.Status = "試合終了";
        var result = Assert.Single(ScheduleFetcher.SelectDivisionWithCache(new[] { Fixture(28, null) }, new[] { old }, "failed"));
        Assert.Equal("", result.Status);
        Assert.Null(result.AwayScore);
    }

    [Fact]
    public void Partial_live_update_without_status_does_not_keep_old_finished_status()
    {
        var old = Fixture(21, 14);
        old.Status = "試合終了";
        var result = Assert.Single(ScheduleFetcher.MergeRegularSeason(new[] { old }, new[] { Fixture(28, null) }));
        Assert.Equal("", result.Status);
        Assert.Equal(28, result.HomeScore);
        Assert.Null(result.AwayScore);
    }

    [Fact]
    public void Live_status_without_scores_does_not_retain_previous_completed_score_pair()
    {
        var old = Fixture(21, 14);
        old.Status = "試合終了";
        var live = Fixture(null, null);
        live.Status = "LIVE";
        var result = Assert.Single(ScheduleFetcher.MergeRegularSeason(new[] { old }, new[] { live }));
        Assert.Equal("LIVE", result.Status);
        Assert.Null(result.HomeScore);
        Assert.Null(result.AwayScore);
    }

    [Fact]
    public void Duplicate_rows_with_same_official_id_are_one_candidate_for_an_idless_live_detail()
    {
        var first = Fixture(null, null, "123");
        var duplicate = Fixture(null, null, "123");
        duplicate.Kickoff = "14:00";
        var update = Fixture(17, 12, "");
        update.MatchInfoUrl = "";
        var result = Assert.Single(ScheduleFetcher.MergeRegularSeason(new[] { first, duplicate }, new[] { update }));
        Assert.Equal(17, result.HomeScore);
        Assert.Equal(12, result.AwayScore);
        Assert.Equal("123", result.MatchId);
    }
}
