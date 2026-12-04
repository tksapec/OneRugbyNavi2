using System.Globalization;
using Microsoft.Maui.Storage;

namespace OneRugbyNavi2;

public sealed class HomePage : ContentPage
{
    private const string FavoriteTeamsKey = "FavoriteTeams.v2";
    private readonly VerticalStackLayout _cards = new() { Padding = new Thickness(16, 8), Spacing = 12 };
    private readonly Label _status = PageStyles.MutedLabel("今季の日程を確認しています...");
    private readonly SemaphoreSlim _refreshGate = new(1, 1);
    private IReadOnlyList<MatchItem> _seasonMatches = Array.Empty<MatchItem>();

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
            try
            {
                var attendancePlans = await AttendancePlanStore.LoadAndRefreshAsync();
                var now = ScheduleSemantics.ToJapanWallTime(DateTimeOffset.UtcNow);
                var nextAttendance = attendancePlans
                    .Where(plan => !plan.Attended && AttendancePlanStore.GetDisplayStatus(plan) is "予定" or "日程変更" or "日時未定")
                    .Select(plan => AttendancePlanStore.ToMatch(plan))
                    .Where(match => ScheduleViewModel.TryGetMatchDate(match, out var date) && date.Date >= now.Date &&
                        (!ScheduleViewModel.TryGetMatchStart(match, out var start) || start >= now))
                    .OrderBy(match => ScheduleViewModel.TryGetMatchStart(match, out var start) ? start : DateTime.MaxValue)
                    .FirstOrDefault();
                _cards.Add(MatchCard("次の観戦予定", nextAttendance,
                    nextAttendance is null ? "観戦予定はありません。試合詳細から登録できます。" : null));
            }
            catch (Exception ex)
            {
                _cards.Add(Card("観戦予定", "端末内の予定を読み込めませんでした。日程表示は続けます。"));
                System.Diagnostics.Debug.WriteLine(ex);
            }
            _cards.Add(ActionButton("観戦予定一覧", async () => await Shell.Current.GoToAsync(nameof(AttendancePlanPage))));

            var seasonYear = SeasonCatalog.CurrentSeasonStartYear;
            var seasonKey = seasonYear.ToString(CultureInfo.InvariantCulture);
            var seasonLabel = SeasonCatalog.ToSeasonLabel(seasonKey);
            var data = await ScheduleCacheStore.LoadAsync(seasonKey, seasonLabel);
            if (data is null)
            {
                _seasonMatches = Array.Empty<MatchItem>();
                _status.Text = $"{seasonLabel}の日程データはまだありません。過去シーズンの試合は今季の予定には表示しません。";
                _cards.Add(_status);
                _cards.Add(ActionButton("今季の日程を取得", OpenCurrentSeasonAsync));
                PageStyles.ApplyTheme(this);
                return;
            }

            if (!HasMatches(data))
            {
                _seasonMatches = Array.Empty<MatchItem>();
                _status.Text = data.LastSuccessAt is null
                    ? $"{seasonLabel}の日程取得に成功していません。以前の取得結果があれば日程画面で確認できます。"
                    : data.IsPartial
                        ? $"{seasonLabel}の日程の一部を取得できませんでした。日程画面で通信後に再確認してください。"
                        : $"{seasonLabel}の取得済み日程に表示対象の試合はありません。更新時刻を確認してください。";
                _cards.Add(_status);
                _cards.Add(ActionButton("今季の日程を確認・更新", OpenCurrentSeasonAsync));
                PageStyles.ApplyTheme(this);
                return;
            }

            var saved = data.SavedAt.ToLocalTime().ToString("yyyy/M/d H:mm", CultureInfo.GetCultureInfo("ja-JP"));
            _status.Text = $"{seasonLabel} · 最終成功 {saved}" + (data.IsPartial ? " · 一部取得" : " · オフライン対応");
            _cards.Add(_status);
            _seasonMatches = ToMatchItems(data).ToArray();

            var favoriteResult = FavoriteTeamLogic.Load(Preferences.Get(FavoriteTeamsKey, ""), Preferences.Get("FavoriteTeam", ""));
            if (favoriteResult.Favorites.Count == 0)
            {
                _cards.Add(Card("お気に入りチーム", "チームを登録すると、次の試合と直近の試合を確認できます。",
                    ActionButton("チームを選ぶ", async () => await Shell.Current.GoToAsync("//TeamListPage"))));
            }
            else
            {
                var matches = ToMatchItems(data).Where(match => FavoriteTeamLogic.MatchAnyFavorite(match, favoriteResult.Favorites)).ToArray();
                var now = ScheduleSemantics.ToJapanWallTime(DateTimeOffset.UtcNow);
                var dated = matches.Select(match => (Match: match, HasDate: ScheduleViewModel.TryGetMatchDate(match, out var date), Date: date,
                    HasStart: ScheduleViewModel.TryGetMatchStart(match, out var start), Start: start)).ToArray();
                var upcoming = dated.Where(row => row.HasDate && row.Date.Date >= now.Date && !row.Match.IsCompleted && !row.Match.IsInProgress &&
                                                  !IsCancelled(row.Match.MatchStatus) && (!row.HasStart || row.Start >= now))
                    .OrderBy(row => row.Date).ThenBy(row => row.HasStart ? 0 : 1).ThenBy(row => row.HasStart ? row.Start : DateTime.MaxValue)
                    .Select(row => row.Match).FirstOrDefault();
                _cards.Add(MatchCard("お気に入りの次の試合", upcoming,
                    upcoming is null ? "現在の予定はありません。日時未定の試合は日程画面で確認できます。" : null));

                var recent = dated.Where(row => row.HasDate && row.Match.IsCompleted)
                    .OrderByDescending(row => row.Date).ThenByDescending(row => row.HasStart ? row.Start : DateTime.MinValue)
                    .Select(row => row.Match).FirstOrDefault();
                _cards.Add(MatchCard("直近の終了試合", recent,
                    recent is null ? "終了が確認できた試合はありません。スコアは日程画面で確認できます。" : null));

                var weekEnd = now.Date.AddDays(7);
                var week = dated.Where(row => row.HasDate && row.Date.Date < weekEnd &&
                                              ScheduleViewModel.TryMatchPeriod(row.Match, now, ScheduleViewModel.DateRangeFilter.Upcoming))
                    .OrderBy(row => row.Date).ThenBy(row => row.HasStart ? 0 : 1).ThenBy(row => row.HasStart ? row.Start : DateTime.MaxValue)
                    .Select(row => row.Match).ToArray();
                _cards.Add(Card("今後7日間", week.Length == 0 ? "お気に入りチームの試合はありません。" : $"{week.Length}試合"));
                foreach (var match in week) _cards.Add(MatchCard("", match));
            }

            _cards.Add(ActionButton("日程・結果を見る", async () => await Shell.Current.GoToAsync("//SchedulePage")));
            PageStyles.ApplyTheme(this);
        }
        catch (Exception)
        {
            _status.Text = "保存済みの日程を読み込めませんでした。日程画面を開いて再取得してください。";
            _cards.Add(_status);
            _cards.Add(ActionButton("日程を開く", async () => await Shell.Current.GoToAsync("//SchedulePage")));
            PageStyles.ApplyTheme(this);
        }
        finally { _refreshGate.Release(); }
    }

    private static bool HasMatches(ScheduleCacheData data)
        => data.Div1.Count + data.Div2.Count + data.Div3.Count + data.Replacement.Count + data.Other.Count > 0;

    private static bool IsCancelled(string status)
        => ScheduleSemantics.IsCancelledOrPostponed(status);

    private static IReadOnlyList<MatchItem> ToMatchItems(ScheduleCacheData data)
        => data.Div1.Concat(data.Div2).Concat(data.Div3).Concat(data.Replacement).Concat(data.Other).Select(item =>
        {
            var home = SeasonCatalog.GetTeamDisplayName(item.Home, item.SeasonStartYear);
            var away = SeasonCatalog.GetTeamDisplayName(item.Away, item.SeasonStartYear);
            return new MatchItem
            {
                SeasonKey = item.SeasonKey, SeasonLabel = item.SeasonLabel, SeasonStartYear = item.SeasonStartYear,
                CategoryCode = item.CategoryCode, CategoryLabel = item.CategoryLabel, Division = item.Division, Section = item.Round,
                MatchDate = item.Date, KickoffTime = item.Kickoff, Conference = item.Conference,
                HomeTeam = home, AwayTeam = away, Prefecture = item.Pref, Venue = item.Venue,
                VenueDisplayName = VenueNameResolver.Resolve(item.Pref, item.Venue), HomeScore = item.HomeScore, AwayScore = item.AwayScore,
                MatchStatus = item.Status, MatchId = item.MatchId, MatchCode = item.MatchCode,
                MatchInfoUrl = item.MatchInfoUrl, PreviewUrl = item.PreviewUrl, ReportUrl = item.ReportUrl,
                BroadcastText = item.BroadcastText, SourceUrl = item.SourceUrl,
                AreScoresHidden = Preferences.Get(AttendancePlanStore.ScoresHiddenPreferenceKey, false),
                HomeLogoPath = TeamLogoResolver.GetLogoPath(home, item.SeasonStartYear),
                AwayLogoPath = TeamLogoResolver.GetLogoPath(away, item.SeasonStartYear),
                HomeBadgeText = TeamLogoResolver.GetBadgeText(home), AwayBadgeText = TeamLogoResolver.GetBadgeText(away)
            };
        }).ToArray();

    private View MatchCard(string heading, MatchItem? match, string? emptyText = null)
    {
        if (match is null) return Card(heading, emptyText ?? "試合はありません。");
        var stack = new VerticalStackLayout { Spacing = 5 };
        if (!string.IsNullOrWhiteSpace(heading)) stack.Children.Add(new Label { Text = heading, FontSize = 17, FontAttributes = FontAttributes.Bold, TextColor = PageStyles.Navy });
        var date = ScheduleViewModel.TryGetMatchStartJst(match, out var kickoff)
            ? kickoff.ToString("M月d日(ddd) H:mm", CultureInfo.GetCultureInfo("ja-JP"))
            : ScheduleViewModel.TryGetMatchDate(match, out var day) ? day.ToString("M月d日(ddd)", CultureInfo.GetCultureInfo("ja-JP")) + " · 時刻未定" : "日時未定";
        stack.Children.Add(new Label { Text = date, FontSize = 14, FontAttributes = FontAttributes.Bold, TextColor = PageStyles.Blue });
        var teams = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }, ColumnSpacing = 8 };
        if (!string.IsNullOrWhiteSpace(match.HomeLogoPath))
        {
            var logo = new Image { Source = match.HomeLogoPath, WidthRequest = 36, HeightRequest = 36, Aspect = Aspect.AspectFit, VerticalOptions = LayoutOptions.Center };
            SemanticProperties.SetDescription(logo, $"{match.HomeTeam}のロゴ");
            teams.Add(logo, 0, 0);
        }
        teams.Add(new Label { Text = $"{match.HomeTeam} vs {match.AwayTeam}", FontSize = 15, FontAttributes = FontAttributes.Bold,
            TextColor = PageStyles.Text, LineBreakMode = LineBreakMode.WordWrap, VerticalTextAlignment = TextAlignment.Center }, 1, 0);
        if (!string.IsNullOrWhiteSpace(match.AwayLogoPath))
        {
            var logo = new Image { Source = match.AwayLogoPath, WidthRequest = 36, HeightRequest = 36, Aspect = Aspect.AspectFit, VerticalOptions = LayoutOptions.Center };
            SemanticProperties.SetDescription(logo, $"{match.AwayTeam}のロゴ");
            teams.Add(logo, 2, 0);
        }
        stack.Children.Add(teams);
        var venue = string.IsNullOrWhiteSpace(match.VenueCompact) ? "会場未定" : match.VenueCompact;
        stack.Children.Add(new Label { Text = $"{venue} · {match.StatusText}", FontSize = 12, TextColor = PageStyles.Muted, LineBreakMode = LineBreakMode.WordWrap });
        var border = PageStyles.Card(stack);
        SemanticProperties.SetHint(border, $"{match.HomeTeam}対{match.AwayTeam}の詳細を開きます。結果は日程画面で確認できます。");
        border.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(async () => await Navigation.PushAsync(
            new MatchDetailPage(match,
                _seasonMatches.Where(item => item.CategoryCode == "D1").ToArray(),
                _seasonMatches.Where(item => item.CategoryCode == "D2").ToArray(),
                _seasonMatches.Where(item => item.CategoryCode == "D3").ToArray(),
                scheduleCandidates: _seasonMatches))) });
        return border;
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

    private static async Task OpenCurrentSeasonAsync()
    {
        await Shell.Current.GoToAsync("//SchedulePage");
        await Task.Yield();
        if (Shell.Current.CurrentPage is MainPage schedule)
            await schedule.SelectCurrentSeasonAndRefreshAsync();
    }
}
