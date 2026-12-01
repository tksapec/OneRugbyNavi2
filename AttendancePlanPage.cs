using System.Globalization;
using OneRugbyNavi2.Infrastructure;

namespace OneRugbyNavi2;

public sealed class AttendancePlanPage : ContentPage
{
    private readonly VerticalStackLayout _plans = new() { Padding = new Thickness(12, 8), Spacing = 8 };
    private readonly Label _status = PageStyles.MutedLabel("端末内の観戦予定を読み込んでいます...");
    private bool _loading;

    public AttendancePlanPage()
    {
        Title = "観戦予定";
        _plans.Children.Add(PageStyles.NavigationTitle("観戦予定"));
        _plans.Children.Add(_status);
        Content = new ScrollView { Content = _plans };
        PageStyles.ApplyTheme(this);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_loading) return;
        _loading = true;
        try { await LoadAsync(); }
        finally { _loading = false; }
    }

    private async Task LoadAsync()
    {
        _plans.Children.Clear();
        _plans.Children.Add(PageStyles.NavigationTitle("観戦予定"));
        _status.Text = "端末内に保存されている予定のみ表示します。座席・メモは外部共有しません。";
        _plans.Children.Add(_status);
        try
        {
            var plans = await AttendancePlanStore.LoadAndRefreshAsync();
            if (plans.Count == 0)
            {
                _plans.Children.Add(PageStyles.Card(new Label
                {
                    Text = "観戦予定はありません。日程・試合詳細から「観戦予定に追加」を選べます。",
                    TextColor = PageStyles.Text,
                    LineBreakMode = LineBreakMode.WordWrap
                }));
                PageStyles.ApplyTheme(this);
                return;
            }

            foreach (var plan in plans.OrderBy(SortDate).ThenBy(plan => plan.Kickoff, StringComparer.Ordinal))
                _plans.Children.Add(BuildPlanCard(plan));
        }
        catch (Exception ex)
        {
            _status.Text = "観戦予定を読み込めませんでした。端末内データは削除していません。";
            System.Diagnostics.Debug.WriteLine(ex);
        }
        PageStyles.ApplyTheme(this);
    }

    private View BuildPlanCard(AttendancePlan plan)
    {
        var content = new VerticalStackLayout { Spacing = 8 };
        var status = AttendancePlanStore.GetDisplayStatus(plan);
        content.Children.Add(new Label { Text = $"{plan.HomeTeam} vs {plan.AwayTeam}", FontSize = 17,
            FontAttributes = FontAttributes.Bold, TextColor = PageStyles.Navy, LineBreakMode = LineBreakMode.WordWrap });
        content.Children.Add(new Label { Text = $"{plan.SeasonLabel} · {status}", FontSize = 13,
            FontAttributes = FontAttributes.Bold, TextColor = status == "中止・延期" ? PageStyles.WarningText : PageStyles.Blue });
        content.Children.Add(new Label { Text = FormatDate(plan), FontSize = 15, TextColor = PageStyles.Text,
            LineBreakMode = LineBreakMode.WordWrap });
        content.Children.Add(new Label { Text = string.IsNullOrWhiteSpace(plan.Venue) ? "会場未定" : plan.Venue,
            FontSize = 13, TextColor = PageStyles.Muted, LineBreakMode = LineBreakMode.WordWrap });
        if (plan.ScheduleChangedAtUtc.HasValue)
        {
            var oldDate = string.Join(" ", new[] { plan.PreviousMatchDate, plan.PreviousKickoff }.Where(value => !string.IsNullOrWhiteSpace(value)));
            var newDate = string.Join(" ", new[] { plan.MatchDate, plan.Kickoff }.Where(value => !string.IsNullOrWhiteSpace(value)));
            content.Children.Add(new Label { Text = $"日程変更: {oldDate} → {newDate}", FontSize = 13,
                TextColor = PageStyles.WarningText, LineBreakMode = LineBreakMode.WordWrap });
        }
        if (!string.IsNullOrWhiteSpace(plan.Seat)) content.Children.Add(new Label { Text = $"座席: {plan.Seat}", TextColor = PageStyles.Text });
        if (!string.IsNullOrWhiteSpace(plan.Note)) content.Children.Add(new Label { Text = $"メモ: {plan.Note}", TextColor = PageStyles.Text,
            LineBreakMode = LineBreakMode.WordWrap });
        if (plan.SeasonTicketUsed) content.Children.Add(new Label { Text = "シーズンチケットを使用", TextColor = PageStyles.Muted });

        content.Children.Add(ActionButton("試合詳細", async () => await Navigation.PushAsync(new MatchDetailPage(
            AttendancePlanStore.ToMatch(plan), [], [], []))));
        content.Children.Add(ActionButton("座席・メモを編集", async () => await EditDetailsAsync(plan)));
        content.Children.Add(ActionButton(plan.Attended ? "予定に戻す" : "観戦済みにする", async () =>
            await UpdatePlanAsync(plan, attended: !plan.Attended)));
        content.Children.Add(ActionButton(plan.SeasonTicketUsed ? "シーズンチケット使用を解除" : "シーズンチケットを使用", async () =>
            await UpdatePlanAsync(plan, seasonTicketUsed: !plan.SeasonTicketUsed)));
        content.Children.Add(ActionButton("観戦予定から解除", async () => await RemovePlanAsync(plan)));
        return PageStyles.Card(content);
    }

    private async Task EditDetailsAsync(AttendancePlan plan)
    {
        var seat = await DisplayPromptAsync("座席", "座席・エリア（任意、200文字以内）", "保存", "キャンセル", "例: メインスタンド", maxLength: 200,
            initialValue: plan.Seat ?? "");
        if (seat is null) return;
        var note = await DisplayPromptAsync("個人メモ", "自分用のメモ（任意、2,000文字以内）", "保存", "キャンセル", "", maxLength: 2000,
            initialValue: plan.Note ?? "");
        if (note is null) return;
        try
        {
            await AttendancePlanStore.Repository.UpdateAttendancePlanDetailsAsync(plan.PlanKey, EmptyToNull(seat), EmptyToNull(note),
                plan.Attended, plan.SeasonTicketUsed, DateTimeOffset.UtcNow);
            await LoadAsync();
        }
        catch (Exception ex) { await DisplayAlert("保存できません", "座席・メモを保存できませんでした。", "OK"); System.Diagnostics.Debug.WriteLine(ex); }
    }

    private async Task UpdatePlanAsync(AttendancePlan plan, bool? attended = null, bool? seasonTicketUsed = null)
    {
        try
        {
            await AttendancePlanStore.Repository.UpdateAttendancePlanDetailsAsync(plan.PlanKey, plan.Seat, plan.Note,
                attended ?? plan.Attended, seasonTicketUsed ?? plan.SeasonTicketUsed, DateTimeOffset.UtcNow);
            await LoadAsync();
        }
        catch (Exception ex) { await DisplayAlert("更新できません", "観戦予定を更新できませんでした。", "OK"); System.Diagnostics.Debug.WriteLine(ex); }
    }

    private async Task RemovePlanAsync(AttendancePlan plan)
    {
        if (!await DisplayAlert("観戦予定を解除", $"{plan.HomeTeam} vs {plan.AwayTeam} を観戦予定から解除しますか？", "解除", "戻る")) return;
        try
        {
            await AttendancePlanStore.Repository.DeleteAttendancePlanAsync(plan.PlanKey);
            await LoadAsync();
        }
        catch (Exception ex) { await DisplayAlert("解除できません", "観戦予定を解除できませんでした。", "OK"); System.Diagnostics.Debug.WriteLine(ex); }
    }

    private static Button ActionButton(string title, Func<Task> action)
    {
        var button = PageStyles.SecondaryButton(title);
        button.MinimumHeightRequest = 48;
        button.Clicked += async (_, _) => await action();
        return button;
    }

    private static string FormatDate(AttendancePlan plan)
    {
        if (int.TryParse(plan.SeasonKey, out var year) && ScheduleSemantics.TryGetMatchDate(year, plan.MatchDate, out var date))
        {
            var day = date.ToString("M月d日(ddd)", CultureInfo.GetCultureInfo("ja-JP"));
            return string.IsNullOrWhiteSpace(plan.Kickoff) ? $"{day} · 時刻未定" : $"{day} {plan.Kickoff} (日本時間)";
        }
        return "日時未定";
    }

    private static DateTime SortDate(AttendancePlan plan)
        => int.TryParse(plan.SeasonKey, out var year) && ScheduleSemantics.TryGetMatchStart(year, plan.MatchDate, plan.Kickoff, out var date)
            ? date : DateTime.MaxValue;

    private static string? EmptyToNull(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
