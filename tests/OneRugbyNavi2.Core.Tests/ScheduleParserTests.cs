using OneRugbyNavi2;
using System.Net;
using Xunit;

namespace OneRugbyNavi2.Core.Tests;

public sealed class ScheduleParserTests
{
    [Fact]
    public void Cached_match_normalization_preserves_ambiguous_fixture_groups()
    {
        var matches = Enumerable.Range(0, 3).Select(index => new ScheduleFetcher.Item
        {
            SeasonKey = "2026", SeasonStartYear = 2026, CategoryCode = "D1", Date = "2027-01-01",
            Home = "Home RFC", Away = "Away RFC", MatchId = $"unverified-{index}"
        }).ToArray();

        var normalized = ScheduleFetcher.NormalizeCachedMatches(matches);

        Assert.Equal(3, normalized.Count);
    }

    [Fact]
    public void Annual_schedule_parser_distinguishes_recognized_empty_table_from_unknown_response()
    {
        var validEmpty = ScheduleTableParser.ParseWithReadiness(
            "<table><tr><th>ホストチーム</th><th>ビジターチーム</th><th>キックオフ</th><th>開催会場</th></tr></table>",
            "2026", "D1", "https://league-one.jp/schedule/2026/division1");
        var unknown = ScheduleTableParser.ParseWithReadiness("<html><body><table><tr><td>Maintenance</td></tr></table></body></html>",
            "2026", "D1", "https://league-one.jp/schedule/2026/division1");
        Assert.True(validEmpty.Recognized);
        Assert.Empty(validEmpty.Items);
        Assert.False(unknown.Recognized);
    }

    [Fact]
    public void Detail_page_schema_check_accepts_empty_recognized_sections_only()
    {
        Assert.False(ScheduleFetcher.HasRecognizedDetailSchema("<html><body><h2>2026-27シーズン</h2></body></html>"));
        Assert.True(ScheduleFetcher.HasRecognizedDetailSchema("<html><body><div id='tab4'></div></body></html>"));
    }

    [Fact]
    public async Task Overall_deadline_marks_only_the_slow_category_and_keeps_successful_categories()
    {
        using var client = new HttpClient(new SlowDivisionHandler("div2")) { Timeout = Timeout.InfiniteTimeSpan };

        var result = await ScheduleFetcher.FetchSeasonAsync("2026", client, TimeSpan.FromMilliseconds(150));

        Assert.Null(result.Div1Error);
        Assert.Contains("overall schedule refresh timed out", result.Div2Error, StringComparison.OrdinalIgnoreCase);
        Assert.Null(result.Div3Error);
    }

    [Fact]
    public async Task Caller_cancellation_remains_distinct_from_overall_deadline()
    {
        using var client = new HttpClient(new SlowDivisionHandler("/schedule/")) { Timeout = Timeout.InfiniteTimeSpan };
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(40));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            ScheduleFetcher.FetchSeasonAsync("2026", client, TimeSpan.FromSeconds(2), cancellation.Token));
    }

    private sealed class SlowDivisionHandler(string slowPathPart) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri?.AbsolutePath ?? "";
            if (path.Contains(slowPathPart, StringComparison.OrdinalIgnoreCase))
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);

            var html = path == "/schedule/"
                ? "<html><body><h2>2026-27シーズン</h2><div id='tab4'></div></body></html>"
                : "<table><tr><th>ホストチーム</th><th>ビジターチーム</th><th>キックオフ</th><th>開催会場</th></tr></table>";
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(html) };
        }
    }

    [Fact]
    public void Merges_2025_greens_rockets_schedule_alias_with_finished_match_result()
    {
        var annual = new ScheduleFetcher.Item
        {
            SeasonKey = "2025",
            SeasonStartYear = 2025,
            Round = "第2節",
            Date = "12月20日(土)",
            Kickoff = "14:30",
            Home = "花園近鉄ライナーズ",
            Away = "NECグリーンロケッツ東葛",
            Status = "試合前"
        };
        var result = new ScheduleFetcher.Item
        {
            SeasonKey = "2025",
            SeasonStartYear = 2025,
            Round = "第2節",
            Date = "12月20日(土)",
            Kickoff = "14:30",
            Home = "花園近鉄ライナーズ",
            Away = "グリーンロケッツ東葛",
            HomeScore = 40,
            AwayScore = 10,
            Status = "試合終了",
            MatchId = "29367"
        };

        var merged = ScheduleFetcher.MergeRegularSeason(new[] { annual }, new[] { result });

        var match = Assert.Single(merged);
        Assert.Equal(40, match.HomeScore);
        Assert.Equal(10, match.AwayScore);
        Assert.Equal("試合終了", match.Status);
        Assert.Equal("29367", match.MatchId);

        var cached = ScheduleFetcher.NormalizeCachedMatches(new[] { annual, result });
        var cachedMatch = Assert.Single(cached);
        Assert.Equal(40, cachedMatch.HomeScore);
        Assert.Equal(10, cachedMatch.AwayScore);
        Assert.Equal("試合終了", cachedMatch.Status);
    }

    [Fact]
    public void Refresh_preserves_cached_results_when_the_live_detail_page_is_unavailable()
    {
        var currentSchedule = new ScheduleFetcher.Item
        {
            SeasonKey = "2025",
            SeasonStartYear = 2025,
            Round = "第2節",
            Date = "12月20日(土)",
            Home = "花園近鉄ライナーズ",
            Away = "NECグリーンロケッツ東葛",
            Status = "試合前"
        };
        var cachedResult = new ScheduleFetcher.Item
        {
            SeasonKey = "2025",
            SeasonStartYear = 2025,
            Round = "第2節",
            Date = "12月20日(土)",
            Home = "花園近鉄ライナーズ",
            Away = "グリーンロケッツ東葛",
            HomeScore = 40,
            AwayScore = 10,
            Status = "試合終了",
            MatchId = "29367"
        };

        var refreshed = ScheduleFetcher.EnrichWithCachedResults(
            new[] { currentSchedule }, new[] { currentSchedule, cachedResult });

        var match = Assert.Single(refreshed);
        Assert.Equal(40, match.HomeScore);
        Assert.Equal(10, match.AwayScore);
        Assert.Equal("試合終了", match.Status);
        Assert.Equal("29367", match.MatchId);
    }

    [Fact]
    public void Refresh_does_not_apply_a_cached_result_to_a_postponed_fixture()
    {
        var postponed = new ScheduleFetcher.Item
        {
            SeasonKey = "2025",
            SeasonStartYear = 2025,
            Round = "第2節",
            Date = "12月20日(土)",
            Home = "花園近鉄ライナーズ",
            Away = "NECグリーンロケッツ東葛",
            Status = "延期"
        };
        var oldResult = new ScheduleFetcher.Item
        {
            SeasonKey = "2025",
            SeasonStartYear = 2025,
            Round = "第2節",
            Date = "12月20日(土)",
            Home = "花園近鉄ライナーズ",
            Away = "グリーンロケッツ東葛",
            HomeScore = 40,
            AwayScore = 10,
            Status = "試合終了",
            MatchId = "29367"
        };

        var refreshed = ScheduleFetcher.EnrichWithCachedResults(new[] { postponed }, new[] { oldResult });

        var match = Assert.Single(refreshed);
        Assert.Null(match.HomeScore);
        Assert.Null(match.AwayScore);
        Assert.Equal("延期", match.Status);
    }

    [Fact]
    public void Refresh_preserves_finished_status_when_only_old_live_scores_are_cached()
    {
        var finished = new ScheduleFetcher.Item
        {
            SeasonKey = "2026", SeasonStartYear = 2026, CategoryCode = "D1",
            Date = "12月12日", Home = "A", Away = "B", MatchId = "m1", Status = "試合終了"
        };
        var live = new ScheduleFetcher.Item
        {
            SeasonKey = finished.SeasonKey, SeasonStartYear = finished.SeasonStartYear, CategoryCode = finished.CategoryCode,
            Date = finished.Date, Home = finished.Home, Away = finished.Away, MatchId = finished.MatchId,
            Status = "LIVE", HomeScore = 18, AwayScore = 12
        };

        var match = Assert.Single(ScheduleFetcher.EnrichWithCachedResults([finished], [live]));

        Assert.Equal("試合終了", match.Status);
        Assert.Null(match.HomeScore);
        Assert.Null(match.AwayScore);
    }

    [Fact]
    public void Refresh_does_not_match_cached_results_to_a_new_date_in_the_same_round()
    {
        var rescheduled = new ScheduleFetcher.Item
        {
            SeasonKey = "2025",
            SeasonStartYear = 2025,
            Round = "第2節",
            Date = "1月10日(土)",
            Home = "花園近鉄ライナーズ",
            Away = "NECグリーンロケッツ東葛",
            Status = "試合前"
        };
        var oldResult = new ScheduleFetcher.Item
        {
            SeasonKey = "2025",
            SeasonStartYear = 2025,
            Round = "第2節",
            Date = "12月20日(土)",
            Home = "花園近鉄ライナーズ",
            Away = "グリーンロケッツ東葛",
            HomeScore = 40,
            AwayScore = 10,
            Status = "試合終了",
            MatchId = "29367"
        };

        var normalizedCache = ScheduleFetcher.NormalizeCachedMatches(new[] { rescheduled, oldResult });
        Assert.Equal(2, normalizedCache.Count);

        var refreshed = ScheduleFetcher.EnrichWithCachedResults(new[] { rescheduled }, normalizedCache);

        var match = Assert.Single(refreshed);
        Assert.Null(match.HomeScore);
        Assert.Null(match.AwayScore);
        Assert.Equal("試合前", match.Status);
    }

    [Theory]
    [InlineData("12月19or20日", "土or日")]
    [InlineData("4月30日or5月1or2日", "土or日or祝")]
    [InlineData("1月30or31日2月6or7日", "土or日")]
    public void Preserves_ambiguous_multi_month_dates(string rawDate, string rawWeekday)
    {
        var html = $"""
            <table><tr><th>節</th><th>日程</th><th>曜日</th><th>キックオフ時間</th><th>ホストチーム VS ビジターチーム</th><th>開催会場</th></tr>
            <tr><td>第2節</td><td>{rawDate}</td><td>{rawWeekday}</td><td>未定</td>
            <td><div class="schedule-team"><div>チームA</div><div>v</div><div>チームB</div></div></td><td>未定</td></tr></table>
            """;

        var match = Assert.Single(ScheduleTableParser.Parse(
            html, "2026", "D2", "https://league-one.jp/content/schedule_table/2026/div2"));

        Assert.Contains(rawDate, match.Date, StringComparison.Ordinal);
        Assert.Contains(rawWeekday, match.Date, StringComparison.Ordinal);
    }

    [Fact]
    public void Preserves_ambiguous_date_and_current_official_team_names()
    {
        const string html = """
            <table class="schedule-table">
              <thead><tr><th>節</th><th colspan="2">日程</th><th>キックオフ時間</th><th>ホストチーム VS ビジターチーム</th><th colspan="2">開催会場</th></tr></thead>
              <tbody><tr>
                <td>第2節</td><td>12月19or20日</td><td>土or日</td><td>未定</td>
                <td><div class="schedule-team"><div>リコーブラックラムズ東京</div><div>v</div><div>栃木ホンダヒート</div></div></td>
                <td>東京</td><td>秩父宮</td>
              </tr></tbody>
            </table>
            """;

        var result = ScheduleTableParser.Parse(
            html,
            "2026",
            "D1",
            "https://league-one.jp/content/schedule_table/2026/div1");

        var match = Assert.Single(result);
        Assert.Equal("2026", match.SeasonKey);
        Assert.Equal("D1", match.CategoryCode);
        Assert.Equal("第2節", match.Round);
        Assert.Contains("12月19or20日", match.Date, StringComparison.Ordinal);
        Assert.Contains("土or日", match.Date, StringComparison.Ordinal);
        Assert.Equal("リコーブラックラムズ東京", match.Home);
        Assert.Equal("栃木ホンダヒート", match.Away);
        Assert.Equal("未定", match.Kickoff);
        Assert.Equal("未定", match.Status);
        Assert.Equal("", match.Conference);
    }

    [Fact]
    public void Failed_division_keeps_fresh_rows_and_adds_missing_cached_rows()
    {
        var cached = new ScheduleFetcher.Item { Home = "A", Away = "B", SeasonStartYear = 2026, Date = "12月1日" };
        Assert.Same(cached, Assert.Single(ScheduleFetcher.SelectDivisionWithCache([], [cached], "network error")));
        Assert.Empty(ScheduleFetcher.SelectDivisionWithCache([], [cached], null));
        var current = new ScheduleFetcher.Item { Home = "C", Away = "D", SeasonStartYear = 2026, Date = "12月2日" };
        var merged = ScheduleFetcher.SelectDivisionWithCache([current], [cached], "network error");
        Assert.Equal(2, merged.Count);
        Assert.Contains(current, merged);
        Assert.Contains(cached, merged);
        Assert.Same(current, Assert.Single(ScheduleFetcher.SelectDivisionWithCache([current], [cached], null)));
    }

    [Fact]
    public void Partial_cache_does_not_restore_old_scores_onto_a_cancelled_fresh_fixture()
    {
        var current = new ScheduleFetcher.Item
        {
            SeasonStartYear = 2026, Home = "Club A", Away = "Club B", Date = "12月1日", MatchId = "match-1", Status = "中止"
        };
        var cached = new ScheduleFetcher.Item
        {
            SeasonStartYear = 2026, Home = "Club A", Away = "Club B", Date = "12月1日", MatchId = "match-1", HomeScore = 21, AwayScore = 14, Status = "試合終了"
        };

        var merged = Assert.Single(ScheduleFetcher.SelectDivisionWithCache([current], [cached], "annual source failed"));

        Assert.Equal("中止", merged.Status);
        Assert.Null(merged.HomeScore);
        Assert.Null(merged.AwayScore);
    }

    [Fact]
    public void Reports_official_index_vs_division_schedule_conflict_without_rewriting_schedule()
    {
        var d3Fixture = new ScheduleFetcher.Item { Home = "川越狭山セコムラガッツ", Away = "中国電力レッドレグリオンズ" };
        var d2Fixture = new ScheduleFetcher.Item { Home = "川越狭山セコムラガッツ", Away = "マツダスカイアクティブズ広島" };

        var currentTeams = SeasonCatalog.Teams2026
            .Select(team => new TeamIndexEntry(team.LeagueOneTeamId, team.TeamName, team.DivisionCode, team.TeamUrl, team.LogoUrl))
            .ToArray();
        var warning = ScheduleFetcher.BuildDivisionConsistencyWarning(
            Array.Empty<ScheduleFetcher.Item>(),
            new[] { d2Fixture },
            Array.Empty<ScheduleFetcher.Item>(),
            currentTeams);

        Assert.Null(warning);
        var staleScheduleWarning = ScheduleFetcher.BuildDivisionConsistencyWarning(
            Array.Empty<ScheduleFetcher.Item>(),
            Array.Empty<ScheduleFetcher.Item>(),
            new[] { d3Fixture },
            currentTeams);
        Assert.Contains("川越狭山セコムラガッツ", staleScheduleWarning, StringComparison.Ordinal);
        Assert.Equal("川越狭山セコムラガッツ", d2Fixture.Home);
    }
}
