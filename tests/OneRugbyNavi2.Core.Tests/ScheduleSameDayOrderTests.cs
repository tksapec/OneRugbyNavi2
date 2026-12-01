using OneRugbyNavi2;
using Xunit;

namespace OneRugbyNavi2.Core.Tests;

public sealed class ScheduleSameDayOrderTests
{
    [Theory]
    [InlineData(ScheduleViewModel.DateRangeFilter.Upcoming, 2099, "early", "late", "unknown")]
    [InlineData(ScheduleViewModel.DateRangeFilter.Past, 2020, "late", "early", "unknown")]
    public void Period_filter_orders_same_day_by_kickoff_and_puts_unknown_last(
        ScheduleViewModel.DateRangeFilter filter, int year, string first, string second, string third)
    {
        ScheduleFetcher.Item Item(string name, string kickoff) => new()
        {
            SeasonStartYear = year,
            Date = "12月12日",
            Kickoff = kickoff,
            Home = name,
            Away = "away"
        };
        var vm = new ScheduleViewModel();
        vm.SetItems(new[] { Item("unknown", "未定"), Item("late", "15:00"), Item("early", "12:00") },
            Array.Empty<ScheduleFetcher.Item>(), Array.Empty<ScheduleFetcher.Item>());
        vm.PeriodFilter = filter;
        vm.ApplyFilters();
        Assert.Equal(new[] { first, second, third }, vm.FilteredItems.Select(match => match.HomeTeam));
    }

    [Theory]
    [InlineData(ScheduleViewModel.DateRangeFilter.Upcoming, 2099)]
    [InlineData(ScheduleViewModel.DateRangeFilter.Past, 2020)]
    public void Equal_kickoff_times_keep_the_original_order(ScheduleViewModel.DateRangeFilter filter, int year)
    {
        var vm = new ScheduleViewModel();
        vm.SetItems(new[]
        {
            new ScheduleFetcher.Item { SeasonStartYear = year, Date = "12月12日", Kickoff = "13:00", Home = "first", Away = "away" },
            new ScheduleFetcher.Item { SeasonStartYear = year, Date = "12月12日", Kickoff = "13:00", Home = "second", Away = "away" }
        }, Array.Empty<ScheduleFetcher.Item>(), Array.Empty<ScheduleFetcher.Item>());
        vm.PeriodFilter = filter;
        vm.ApplyFilters();
        Assert.Equal(new[] { "first", "second" }, vm.FilteredItems.Select(match => match.HomeTeam));
    }
}
