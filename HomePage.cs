using System.Globalization;
using Microsoft.Maui.Storage;

namespace OneRugbyNavi2;

public sealed class HomePage : ContentPage
{
    private const string FavoriteTeamsKey = "FavoriteTeams.v2";
    private readonly VerticalStackLayout _cards = new() { Padding = new Thickness(16, 8), Spacing = 12 };
    private readonly Label _status = PageStyles.MutedLabel("保存済みの日程を確認しています...");
    private readonly SemaphoreSlim _refreshGate = new(1, 1);

    public HomePage()
    {
        Title = "ホーム";
        _cards.Children.Add(PageStyles.NavigationTitle("One Rugby Navi2"));
        _cards.Children.Add(_status);
        Content = new ScrollView { Content = _cards };
        PageStyles.ApplyTheme(this);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await RefreshAsync();
    }

    private async Task RefreshAsync()
    {
        if (!await _refreshGate.WaitAsync(0)) return;
        try
        {
            _cards.Children.Clear();
            _cards.Children.Add(PageStyles.NavigationTitle("One Rugby Navi2"));
            _cards.Children.Add(_status);
            var data = await ScheduleCacheStore.LoadLatestAsync();
            if (data is null || !data.Div1.Concat(data.Div2).Concat(data.Div3).Concat(data.Replacement).Concat(data.Other).Any())
            {
                _status.Text = "日程データはまだありません。通信状況を確認して日程を開くと、取得済みの情報がここに表示されます。";
                _cards.Add(ActionButton("日程を開く", async () => await Shell.Current.GoToAsync("//SchedulePage")));
                return;
            }

            var statusText = $"{data.SeasonLabel} · 最終更新 {data.SavedAt.ToLocalTime():yyyy/M/d H:mm}" + (data.IsPartial ? " · 一部取得" : " · 保存済みデータ");
            _status.Text = statusText;
            var favoriteResult = FavoriteTeamLogic.Load(Preferences.Get(FavoriteTeamsKey, ""), Preferences.Get("FavoriteTeam", ""));
            var favorites = favoriteResult.Favorites;
            if (favorites.Count == 0)
            {
                _cards.Add(Card("お気に入りチーム", "チームを登録すると、次の試合と直近の結果をホームで確認できます。",
                    ActionButton("チームを選ぶ", async () => await Shell.Current.GoToAsync("//TeamListPage"))));
            }
            else
            {
                var matches = data.Div1.Concat(data.Div2).Concat(data.Div3).Concat(data.Replacement).Concat(data.Other)
                    .Where(item => FavoriteTeamLogic.MatchAnyFavorite(ToMatchItem(item), favorites))
                    .ToArray();
                var now = JapanNow();
                var upcoming = matches.Select(item => (Item: item, Start: TryGetStart(item)))
                    .Where(entry => entry.Start.HasValue && entry.Start.Value >= now && !IsTerminal(entry.Item.Status))
                    .OrderBy(entry => entry.Start).FirstOrDefault();
                if (upcoming.Item is not null)
                    _cards.Add(Card("お気に入りの次の試合", MatchSummary(upcoming.Item)));
                else
                    _cards.Add(Card("お気に入りの次の試合", "予定されている試合は見つかりませんでした。"));

                var recent = matches.Where(item => item.HomeScore.HasValue && item.AwayScore.HasValue && !IsTerminal(item.Status))
                    .OrderByDescending(TryGetStart).FirstOrDefault();
                _cards.Add(Card("直近の結果", recent is null ? "表示できる結果はありません。" : MatchSummary(recent)));
                var week = matches.Select(item => (Item: item, Start: TryGetStart(item)))
                    .Where(entry => entry.Start.HasValue && entry.Start.Value >= now && entry.Start.Value < now.AddDays(7) && !IsTerminal(entry.Item.Status))
                    .OrderBy(entry => entry.Start).Select(entry => MatchSummary(entry.Item)).ToArray();
                _cards.Add(Card("今後7日間", week.Length == 0 ? "お気に入りチームの試合はありません。" : string.Join("\n", week)));
            }

            _cards.Add(ActionButton("日程・結果を見る", async () => await Shell.Current.GoToAsync("//SchedulePage")));
            PageStyles.ApplyTheme(this);
        }
        catch (Exception)
        {
            _status.Text = "保存済みの日程を読み込めませんでした。日程画面から再取得できます。";
            _cards.Add(ActionButton("日程を開く", async () => await Shell.Current.GoToAsync("//SchedulePage")));
        }
        finally { _refreshGate.Release(); }
    }

    private static View Card(string title, string text, View? action = null)
    {
        var stack = new VerticalStackLayout { Spacing = 8, Children =
        {
            new Label { Text = title, FontSize = 17, FontAttributes = FontAttributes.Bold, TextColor = PageStyles.Navy },
            new Label { Text = text, FontSize = 14, TextColor = PageStyles.Text, LineBreakMode = LineBreakMode.WordWrap }
        }};
        if (action is not null) stack.Children.Add(action);
        return PageStyles.Card(stack);
    }

    private static Button ActionButton(string title, Func<Task> action)
    {
        var button = new Button { Text = title, MinimumHeightRequest = 48, CornerRadius = 12,
            BackgroundColor = PageStyles.Blue, TextColor = Colors.White, FontAttributes = FontAttributes.Bold };
        SemanticProperties.SetHint(button, $"{title}画面へ移動します");
        button.Clicked += async (_, _) => await action();
        return button;
    }

    private static string MatchSummary(ScheduleFetcher.Item item)
    {
        var kickoff = TryGetStart(item);
        var date = kickoff.HasValue ? kickoff.Value.ToString("M/d(ddd) H:mm", CultureInfo.GetCultureInfo("ja-JP")) : item.Date;
        return $"{date} · {item.Home} vs {item.Away} · {item.Status}".TrimEnd(' ', '·');
    }

    private static DateTime? TryGetStart(ScheduleFetcher.Item item)
    {
        var value = $"{item.Date} {item.Kickoff}".Trim();
        return DateTime.TryParse(value, CultureInfo.GetCultureInfo("ja-JP"), DateTimeStyles.AssumeLocal, out var parsed)
            ? parsed : null;
    }

    private static bool IsTerminal(string? status)
        => (status ?? "").Contains("中止", StringComparison.Ordinal) || (status ?? "").Contains("延期", StringComparison.Ordinal) ||
           (status ?? "").Contains("取消", StringComparison.Ordinal) || (status ?? "").Contains("順延", StringComparison.Ordinal);

    private static DateTime JapanNow()
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(OperatingSystem.IsWindows() ? "Tokyo Standard Time" : "Asia/Tokyo");
        return TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, zone).DateTime;
    }

    private static MatchItem ToMatchItem(ScheduleFetcher.Item item) => new()
    {
        HomeTeam = item.Home, AwayTeam = item.Away, SeasonStartYear = item.SeasonStartYear
    };
}
