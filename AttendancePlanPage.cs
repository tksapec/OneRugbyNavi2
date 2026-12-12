using System.Globalization;
using OneRugbyNavi2.Infrastructure;

namespace OneRugbyNavi2;

public sealed class AttendancePlanPage : ContentPage
{
    private readonly VerticalStackLayout _plans = new() { Padding = new Thickness(12, 8), Spacing = 8 };
    private readonly Label _status = PageStyles.MutedLabel("端末内の観戦予定を読み込んでいます...");
    private readonly HashSet<string> _busyPlans = new(StringComparer.Ordinal);
    private bool _loading;

    public AttendancePlanPage()
    {
        Title = "観戦予定";
        _plans.Children.Add(PageStyles.NavigationBackTitle("観戦予定"));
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
        _plans.Children.Add(PageStyles.NavigationBackTitle("観戦予定"));
        _status.Text = "端末内に保存されている予定のみ表示します。座席・メモは共有・送信されず、クラウドバックアップや端末移行にも含まれません。";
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
        var matchSummary = new VerticalStackLayout { Spacing = 8 };
        var status = AttendancePlanStore.GetDisplayStatus(plan);
        matchSummary.Children.Add(new Label { Text = $"{plan.HomeTeam} vs {plan.AwayTeam}", FontSize = 17,
            FontAttributes = FontAttributes.Bold, TextColor = PageStyles.Navy, LineBreakMode = LineBreakMode.WordWrap });
        matchSummary.Children.Add(new Label { Text = $"{plan.SeasonLabel} · {status}", FontSize = 13,
            FontAttributes = FontAttributes.Bold, TextColor = status == "中止・延期" ? PageStyles.WarningText : PageStyles.Blue });
        matchSummary.Children.Add(new Label { Text = FormatDate(plan), FontSize = 15, TextColor = PageStyles.Text,
            LineBreakMode = LineBreakMode.WordWrap });
        matchSummary.Children.Add(new Label { Text = string.IsNullOrWhiteSpace(plan.Venue) ? "会場未定" : plan.Venue,
            FontSize = 13, TextColor = PageStyles.Muted, LineBreakMode = LineBreakMode.WordWrap });
        var summaryTap = new TapGestureRecognizer();
        summaryTap.Tapped += async (_, _) => await OpenMatchDetailsWithFeedbackAsync(plan);
        matchSummary.GestureRecognizers.Add(summaryTap);
        content.Children.Add(matchSummary);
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

        var buttons = new List<Button>();
        content.Children.Add(PlanActionButton("試合詳細", async () => await OpenMatchDetailsAsync(plan)));
        content.Children.Add(PlanActionButton("座席・メモを編集", async () => await EditDetailsAsync(plan)));
        content.Children.Add(PlanActionButton(plan.Attended ? "予定に戻す" : "観戦済みにする", async () =>
            await UpdatePlanAsync(plan, attended: !plan.Attended)));
        content.Children.Add(PlanActionButton(plan.SeasonTicketUsed ? "シーズンチケット使用を解除" : "シーズンチケットを使用", async () =>
            await UpdatePlanAsync(plan, seasonTicketUsed: !plan.SeasonTicketUsed)));
        content.Children.Add(PlanActionButton("観戦予定から解除", async () => await RemovePlanAsync(plan)));
        var card = PageStyles.Card(content);
        SemanticProperties.SetHint(matchSummary, $"{plan.HomeTeam}対{plan.AwayTeam}の試合詳細を開きます");
        return card;

        Button PlanActionButton(string title, Func<Task> action)
        {
            var button = ActionButton(title, async () =>
            {
                if (!_busyPlans.Add(plan.PlanKey)) return;
                foreach (var item in buttons) item.IsEnabled = false;
                try { await action(); }
                finally
                {
                    _busyPlans.Remove(plan.PlanKey);
                    foreach (var item in buttons) item.IsEnabled = true;
                }
            });
            buttons.Add(button);
            return button;
        }
    }

    private async Task OpenMatchDetailsWithFeedbackAsync(AttendancePlan plan)
    {
        if (!_busyPlans.Add(plan.PlanKey)) return;
        try { await OpenMatchDetailsAsync(plan); }
        catch (Exception ex)
        {
            await DisplayAlertAsync("画面を開けません", "試合情報の表示に失敗しました。もう一度お試しください。", "OK");
            System.Diagnostics.Debug.WriteLine(ex);
        }
        finally { _busyPlans.Remove(plan.PlanKey); }
    }

    private async Task OpenMatchDetailsAsync(AttendancePlan plan)
    {
        var result = await AttendancePlanStore.CreateMatchDetailPageAsync(plan,
            logoPathResolver: TeamLogoResolver.GetLogoPath);
        if (!result.MatchedSavedSchedule)
            await DisplayAlertAsync("保存時点の試合情報", "一致する日程キャッシュがないため、観戦予定に保存した情報を表示します。", "OK");
        await Navigation.PushAsync(result.Page);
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
            await AttendancePlanStore.Repository.UpdateAttendancePlanDetailsAsync(plan.PlanKey, EmptyToNull(seat), EmptyToNull(note), DateTimeOffset.UtcNow);
            await LoadAsync();
        }
        catch (Exception ex) { await DisplayAlertAsync("保存できません", "座席・メモを保存できませんでした。", "OK"); System.Diagnostics.Debug.WriteLine(ex); }
    }

    private async Task UpdatePlanAsync(AttendancePlan plan, bool? attended = null, bool? seasonTicketUsed = null)
    {
        try
        {
            if (attended.HasValue)
                await AttendancePlanStore.Repository.UpdateAttendancePlanAttendedAsync(plan.PlanKey, attended.Value, DateTimeOffset.UtcNow);
            if (seasonTicketUsed.HasValue)
                await AttendancePlanStore.Repository.UpdateAttendancePlanSeasonTicketAsync(plan.PlanKey, seasonTicketUsed.Value, DateTimeOffset.UtcNow);
            await LoadAsync();
        }
        catch (Exception ex) { await DisplayAlertAsync("更新できません", "観戦予定を更新できませんでした。", "OK"); System.Diagnostics.Debug.WriteLine(ex); }
    }

    private async Task RemovePlanAsync(AttendancePlan plan)
    {
        if (!await DisplayAlertAsync("観戦予定を解除", $"{plan.HomeTeam} vs {plan.AwayTeam} を観戦予定から解除しますか？", "解除", "戻る")) return;
        try
        {
            await AttendancePlanStore.Repository.DeleteAttendancePlanAsync(plan.PlanKey);
            await LoadAsync();
        }
        catch (Exception ex) { await DisplayAlertAsync("解除できません", "観戦予定を解除できませんでした。", "OK"); System.Diagnostics.Debug.WriteLine(ex); }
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
