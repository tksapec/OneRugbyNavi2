using Microsoft.Maui.ApplicationModel;

namespace OneRugbyNavi2;

public sealed class PlayerDetailPage : ContentPage
{
    private static readonly IReadOnlyDictionary<string, string> FieldLabels = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["nameJa"] = "日本語名",
        ["nameEn"] = "英語名",
        ["aliases"] = "別表記",
        ["currentTeamName"] = "現所属",
        ["division"] = "ディビジョン",
        ["positions"] = "ポジション",
        ["nationalities"] = "国籍",
        ["registrationCategories"] = "リーグ登録区分",
        ["birthDate"] = "生年月日",
        ["heightCm"] = "身長",
        ["weightKg"] = "体重",
        ["schools"] = "出身校",
        ["teamHistory"] = "チーム所属歴",
        ["representativeHistory"] = "代表歴",
        ["leagueOnePlayerId"] = "リーグワン選手ID"
    };

    public PlayerDetailPage(PlayerRecord player)
    {
        ArgumentNullException.ThrowIfNull(player);
        var title = string.IsNullOrWhiteSpace(player.NameJa) ? player.NameEn : player.NameJa;
        Title = title;
        BackgroundColor = PageStyles.Background;
        ToolbarItems.Add(new ToolbarItem("閉じる", null, async () => await Navigation.PopModalAsync()));

        var content = new VerticalStackLayout { Spacing = 12, Padding = new Thickness(16, 12) };
        AddIdentity(content, player, title);
        AddProfile(content, player);
        AddRegistrationCategories(content, player);
        AddTeamHistory(content, player);
        AddRepresentativeHistory(content, player);
        AddSources(content, player);

        Content = PageStyles.WithBottomNavigation(
            this,
            new ScrollView { Content = content },
            BottomNavigationSection.Players,
            isModal: true);
        PageStyles.ApplyTheme(this);
    }

    private static void AddIdentity(VerticalStackLayout content, PlayerRecord player, string title)
    {
        var name = new Label
        {
            Text = title,
            FontSize = 24,
            FontAttributes = FontAttributes.Bold,
            TextColor = PageStyles.Navy
        };
        var english = new Label
        {
            Text = player.NameEn,
            FontSize = 14,
            TextColor = PageStyles.Muted,
            IsVisible = !string.IsNullOrWhiteSpace(player.NameEn)
        };
        var team = new Label
        {
            Text = $"{player.CurrentTeamDisplayName} · {player.Division}" + (player.LifecycleStatus == "active" ? "" : " · 過去選手（現在の所属ではありません）"),
            FontSize = 15,
            FontAttributes = FontAttributes.Bold,
            TextColor = PageStyles.Blue
        };
        content.Add(PageStyles.Card(new VerticalStackLayout { Spacing = 4, Children = { name, english, team } }));
    }

    private static void AddProfile(VerticalStackLayout content, PlayerRecord player)
    {
        var rows = new VerticalStackLayout { Spacing = 8 };
        var positions = player.Positions ?? [];
        AddRow(rows, "ポジション", positions.Count == 0 ? "未登録" : string.Join(" / ", positions));
        if (player.BirthDate is { } birthDate)
        {
            var age = GetAge(birthDate, DateOnly.FromDateTime(DateTime.Today));
            AddRow(rows, "生年月日", $"{birthDate:yyyy年M月d日}（{age}歳）");
        }
        if (player.Nationalities is { Count: > 0 } nationalities)
            AddRow(rows, "国籍", string.Join(" / ", nationalities));
        if (player.RegistrationCategories is { Count: > 0 } categories)
        {
            var categoryText = categories.Where(category => category is not null)
                .OrderByDescending(category => category.Season, StringComparer.Ordinal)
                .Select(category => $"{category.Season} {category.Category}（{VerificationStatusLabel(category.VerificationStatus)}）");
            var value = string.Join(" / ", categoryText);
            if (value.Length > 0) AddRow(rows, "リーグ登録区分", value);
        }
        if (player.HeightCm.HasValue || player.WeightKg.HasValue)
        {
            AddRow(rows, "身長・体重", $"{Format(player.HeightCm, "cm")} / {Format(player.WeightKg, "kg")}");
        }
        var schoolsNotInHistory = (player.Schools ?? []).Where(school => !string.IsNullOrWhiteSpace(school))
            .Where(school => !(player.TeamHistory ?? []).Any(history => history is not null &&
                (history.Type is "highSchool" or "university") &&
                PlayerTeamHistoryDisplayGroup.SameInstitutionName(school, history.TeamName)))
            .Distinct(StringComparer.Ordinal).ToArray();
        if (schoolsNotInHistory.Length > 0) AddRow(rows, "出身校", string.Join(" / ", schoolsNotInHistory));
        if (player.Aliases is { Count: > 0 } aliases) AddRow(rows, "別表記・検索語", string.Join(" / ", aliases));
        if (!string.IsNullOrWhiteSpace(player.LeagueOnePlayerId)) AddRow(rows, "リーグワン選手ID", player.LeagueOnePlayerId);
        content.Add(Section("プロフィール", rows));
    }

    private void AddRegistrationCategories(VerticalStackLayout content, PlayerRecord player)
    {
        if (player.RegistrationCategories is not { Count: > 0 } categories) return;
        var rows = new VerticalStackLayout { Spacing = 8 };
        foreach (var category in categories.OrderByDescending(row => row.Season, StringComparer.Ordinal))
        {
            var effective = category.ValidFrom is null && category.ValidTo is null ? "適用期間: 未記録" :
                $"適用期間: {category.ValidFrom?.ToString("yyyy-MM-dd") ?? "開始日未記録"} ～ {category.ValidTo?.ToString("yyyy-MM-dd") ?? "終了日未記録"}";
            AddRow(rows, $"{category.Season} カテゴリ{category.Category}（{VerificationStatusLabel(category.VerificationStatus)}）", effective);
            foreach (var source in category.Sources ?? [])
            {
                if (source is null) continue;
                var line = new Label
                {
                    Text = $"出典: {source.Publisher} · 確認 {source.CheckedOn?.ToString("yyyy-MM-dd") ?? "日付未記録"}",
                    FontSize = 12, TextColor = PageStyles.Blue, TextDecorations = TextDecorations.Underline,
                    LineBreakMode = LineBreakMode.WordWrap
                };
                var tap = new TapGestureRecognizer();
                tap.Tapped += async (_, _) => await OpenSourceAsync(source.Url);
                line.GestureRecognizers.Add(tap);
                SemanticProperties.SetHint(line, "登録区分を確認した出典ページを開きます");
                rows.Add(line);
            }
        }
        content.Add(Section("登録カテゴリと根拠", rows));
    }

    private static string VerificationStatusLabel(string status) => status switch
    {
        "official" => "公式確認",
        "secondary" => "二次資料",
        "conflict" => "情報源に競合あり",
        _ => "未確認"
    };

    private static void AddTeamHistory(VerticalStackLayout content, PlayerRecord player)
    {
        var histories = PlayerTeamHistoryDisplayGroup.Create(player);
        var rows = new VerticalStackLayout { Spacing = 8 };
        if (histories.Count == 0)
        {
            AddRow(rows, "所属歴", "このデータで確認できる所属期間はありません。");
        }
        else foreach (var history in histories)
        {
            var row = new VerticalStackLayout
            {
                Spacing = 2,
                Children =
                {
                    new Label { Text = $"{PlayersPage.HistoryTypeLabel(history.Type)} · {history.TeamName}", FontSize = 14, TextColor = PageStyles.Text },
                    new Label { Text = history.Periods, FontSize = 12, TextColor = PageStyles.Muted }
                }
            };
            rows.Add(row);
        }
        rows.Add(new Label
        {
            Text = "出典で確認できた履歴のみを表示しています。記録のない期間は在籍の有無を確認できていません。",
            FontSize = 12,
            TextColor = PageStyles.Muted
        });
        content.Add(Section("経歴（高校・大学・クラブ）", rows));
    }

    private static void AddRepresentativeHistory(VerticalStackLayout content, PlayerRecord player)
    {
        var rows = new VerticalStackLayout { Spacing = 8 };
        foreach (var history in player.RepresentativeHistory ?? [])
        {
            if (history is null) continue;
            var details = new List<string>();
            if (!string.IsNullOrWhiteSpace(history.Level)) details.Add(history.Level);
            if (history.Caps is { } caps) details.Add($"{caps}キャップ");
            if (history.Seasons is { Count: > 0 } seasons) details.Add(string.Join(", ", seasons));
            AddRow(rows, history.TeamName, string.Join(" · ", details));
        }
        if (rows.Children.Count == 0) return;
        content.Add(Section("代表歴", rows));
    }

    private void AddSources(VerticalStackLayout content, PlayerRecord player)
    {
        if (player.Sources is not { Count: > 0 } sources) return;
        var rows = new VerticalStackLayout { Spacing = 10 };
        foreach (var source in sources)
        {
            if (source is null) continue;
            var publisher = new Label
            {
                Text = source.Publisher,
                FontSize = 14,
                FontAttributes = FontAttributes.Bold,
                TextColor = PageStyles.Navy
            };
            var checkedOn = new Label
            {
                Text = source.CheckedOn is { } date ? $"確認日: {date:yyyy-MM-dd}" : "確認日: 未記録",
                FontSize = 12,
                TextColor = PageStyles.Muted
            };
            var fields = (source.Fields ?? [])
                .Select(field => FieldLabels.TryGetValue(field, out var label) ? label : field)
                .Distinct(StringComparer.Ordinal);
            var supportedFacts = new Label
            {
                Text = $"確認した項目: {string.Join("・", fields)}",
                FontSize = 12,
                TextColor = PageStyles.Text
            };
            var open = PageStyles.SecondaryButton("出典ページを開く");
            open.HorizontalOptions = LayoutOptions.Start;
            open.Clicked += async (_, _) => await OpenSourceAsync(source.Url);
            rows.Add(new VerticalStackLayout { Spacing = 3, Children = { publisher, checkedOn, supportedFacts, open } });
        }
        content.Add(Section("出典", rows));
    }

    private static View Section(string title, View body)
    {
        var heading = new Label
        {
            Text = title,
            FontSize = 16,
            FontAttributes = FontAttributes.Bold,
            TextColor = PageStyles.Navy
        };
        return PageStyles.Card(new VerticalStackLayout { Spacing = 10, Children = { heading, body } });
    }

    private static void AddRow(VerticalStackLayout rows, string label, string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return;
        var title = new Label
        {
            Text = label,
            FontSize = 12,
            TextColor = PageStyles.Muted
        };
        var text = new Label
        {
            Text = value,
            FontSize = 14,
            TextColor = PageStyles.Text
        };
        rows.Add(new VerticalStackLayout { Spacing = 2, Children = { title, text } });
    }

    private async Task OpenSourceAsync(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https")) return;
        try
        {
            await Browser.Default.OpenAsync(uri, BrowserLaunchMode.SystemPreferred);
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("出典", $"ページを開けませんでした。\n{ex.Message}", "閉じる");
        }
    }

    private static int GetAge(DateOnly birthDate, DateOnly today)
    {
        var age = today.Year - birthDate.Year;
        if (birthDate > today.AddYears(-age)) age--;
        return age;
    }

    private static string Format(int? value, string suffix) => value is { } number ? $"{number}{suffix}" : "未登録";

}
