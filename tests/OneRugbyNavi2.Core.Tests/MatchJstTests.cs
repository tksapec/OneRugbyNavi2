using OneRugbyNavi2;
using Xunit;

namespace OneRugbyNavi2.Core.Tests;

public class MatchJstTests
{
    [Fact]
    public void Calendar_uses_japan_time_independent_of_local_timezone()
    {
        var match = new MatchItem { SeasonStartYear = 2026, MatchDate = "12月12日", KickoffTime = "13:00" };
        Assert.True(ScheduleViewModel.TryGetMatchStartJst(match, out var start));
        Assert.Equal(TimeSpan.FromHours(9), start.Offset);
        Assert.Equal(new DateTimeOffset(2026, 12, 12, 4, 0, 0, TimeSpan.Zero), start.ToUniversalTime());
        Assert.Equal(new DateTimeOffset(2026, 12, 12, 6, 0, 0, TimeSpan.Zero), start.AddHours(2).ToUniversalTime());
    }

    [Theory]
    [InlineData("未定", "13:00")]
    [InlineData("12月12日", "未定")]
    [InlineData("2月30日", "13:00")]
    [InlineData("12月12日", "25:00")]
    public void Invalid_time_is_not_accepted(string date, string kickoff)
    {
        Assert.False(ScheduleViewModel.TryGetMatchStartJst(new MatchItem { SeasonStartYear = 2026, MatchDate = date, KickoffTime = kickoff }, out _));
    }

    [Fact]
    public void Utc_year_boundary_converts_to_japan_calendar_day()
    {
        var jst = ScheduleViewModel.ToJapanWallTime(new DateTimeOffset(2026, 12, 31, 15, 0, 0, TimeSpan.Zero));
        Assert.Equal(new DateTime(2027, 1, 1), jst);
        Assert.Equal(DateTimeKind.Unspecified, jst.Kind);
    }
}
