using OneRugbyNavi2;
using System.Globalization;
using System.Text.Json;
using Xunit;

public sealed class ScheduleSemanticsTests
{
    [Theory]
    [InlineData("2026-12-31T14:59:00+00:00", 2026)]
    [InlineData("2026-12-31T15:00:00+00:00", 2026)]
    [InlineData("2027-08-31T14:59:00+00:00", 2026)]
    [InlineData("2027-08-31T15:00:00+00:00", 2027)]
    [InlineData("2027-09-01T00:00:00+09:00", 2027)]
    public void Season_boundary_uses_japan_calendar(string instant, int expected)
        => Assert.Equal(expected, ScheduleSemantics.GetCurrentSeasonStartYear(DateTimeOffset.Parse(instant)));

    [Theory]
    [InlineData(2026, "12月12日", 2026, 12, 12)]
    [InlineData(2026, "1月3日", 2027, 1, 3)]
    [InlineData(2026, "2027年1月3日", 2027, 1, 3)]
    public void Date_parser_resolves_season_year_and_explicit_year(int season, string text, int year, int month, int day)
    {
        Assert.True(ScheduleSemantics.TryGetMatchDate(season, text, out var date));
        Assert.Equal(new DateTime(year, month, day), date);
    }

    [Theory]
    [InlineData("12月 or 1月", "未定")]
    [InlineData("12月12日 or 12月19日", "13:00")]
    [InlineData("1月3日", "25:00")]
    [InlineData("2月30日", "13:00")]
    public void Ambiguous_or_invalid_date_and_time_are_not_guessed(string date, string time)
        => Assert.False(ScheduleSemantics.TryGetMatchStartJst(2026, date, time, out _));

    [Fact]
    public void Kickoff_is_always_interpreted_as_japan_wall_time()
    {
        Assert.True(ScheduleSemantics.TryGetMatchStartJst(2026, "12月12日", "13:00", out var start));
        Assert.Equal(TimeSpan.FromHours(9), start.Offset);
        Assert.Equal(new DateTimeOffset(2026, 12, 12, 4, 0, 0, TimeSpan.Zero), start.ToUniversalTime());
    }

    [Theory]
    [InlineData(2026, "12月12日", "13:00", "2026/12/12 (土) 13:00")]
    [InlineData(2026, "1月3日", "09:05", "2027/01/03 (日) 09:05")]
    [InlineData(2026, "2028年2月29日", "14:30", "2028/02/29 (火) 14:30")]
    public void Match_item_formats_explicit_japanese_wall_date( int season, string date, string time, string expected)
    {
        var originalCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            var item = new MatchItem { SeasonStartYear = season, MatchDate = date, KickoffTime = time };
            Assert.Equal(expected, item.DateTimeDisplay);
        }
        finally { CultureInfo.CurrentCulture = originalCulture; }
    }

    [Theory]
    [InlineData("", "13:00", "日付未定 · 13:00")]
    [InlineData("12月12日 or 12月19日", "13:00", "12月12日 or 12月19日 · 13:00")]
    [InlineData("12月12日〜13日", "13:00", "12月12日〜13日 · 13:00")]
    [InlineData("12月12日から13日", "13:00", "12月12日から13日 · 13:00")]
    [InlineData("2月30日", "13:00", "2月30日 · 13:00")]
    [InlineData("12月12日", "", "2026/12/12 (土) 開始時刻未定")]
    [InlineData("12月12日", "25:00", "2026/12/12 (土) 開始時刻不明 (25:00)")]
    public void Match_item_preserves_unresolved_date_or_time_without_guessing(string date, string time, string expected)
    {
        var item = new MatchItem { SeasonStartYear = 2026, MatchDate = date, KickoffTime = time };
        Assert.Equal(expected, item.DateTimeDisplay);
    }

    [Fact]
    public void Date_display_is_not_added_to_serialized_match_data()
    {
        var json = JsonSerializer.Serialize(new MatchItem
        {
            SeasonStartYear = 2026, MatchDate = "12月12日", KickoffTime = "13:00", MatchId = "fixture"
        });
        Assert.DoesNotContain("DateTimeDisplay", json, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("LIVE", 12, 7, false)]
    [InlineData("試合終了", null, null, true)]
    [InlineData("", 12, 7, true)]
    [InlineData("延期", 12, 7, false)]
    public void Match_completion_is_distinct_from_live_and_postponed(string status, int? home, int? away, bool complete)
        => Assert.Equal(complete, ScheduleSemantics.IsCompleted(status, home, away));
}
