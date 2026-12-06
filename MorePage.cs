namespace OneRugbyNavi2;

public sealed class MorePage : ContentPage
{
    public MorePage()
    {
        Title = "その他";
        var stack = new VerticalStackLayout { Padding = new Thickness(16, 8), Spacing = 10 };
        stack.Add(PageStyles.NavigationTitle("その他"));
        stack.Add(new Label { Text = "公式情報、更新操作、アプリ情報", FontSize = 14, TextColor = PageStyles.Muted, Margin = new Thickness(16, 0, 16, 4) });
        stack.Add(NavigateButton("観戦予定", async () => await Shell.Current.GoToAsync(nameof(AttendancePlanPage))));
        var hideScores = new Switch { IsToggled = Preferences.Get(AttendancePlanStore.ScoresHiddenPreferenceKey, false),
            VerticalOptions = LayoutOptions.Center, MinimumWidthRequest = 52, MinimumHeightRequest = 48 };
        hideScores.Toggled += (_, args) => Preferences.Set(AttendancePlanStore.ScoresHiddenPreferenceKey, args.Value);
        stack.Add(PageStyles.Card(new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
            MinimumHeightRequest = 52,
            Children =
            {
                new Label { Text = "スコアを非表示", FontSize = 16, FontAttributes = FontAttributes.Bold,
                    TextColor = PageStyles.Navy, VerticalTextAlignment = TextAlignment.Center },
                hideScores.Column(1)
            }
        }));
        stack.Add(NavigateButton("公式順位表", async () => await Browser.Default.OpenAsync("https://league-one.jp/standings/")));
        stack.Add(NavigateButton("ランキング", async () => await Shell.Current.GoToAsync(nameof(RankingPage))));
        stack.Add(NavigateButton("選手データを確認・更新", async () => await Shell.Current.GoToAsync("//PlayersPage")));
        stack.Add(NavigateButton("アプリ情報", async () => await Shell.Current.GoToAsync(nameof(InfoPage))));
        Content = new ScrollView { Content = stack };
        PageStyles.ApplyTheme(this);
    }

    private static Button NavigateButton(string text, Func<Task> action)
    {
        var button = new Button { Text = text, MinimumHeightRequest = 52, CornerRadius = 12, BackgroundColor = PageStyles.Surface,
            TextColor = PageStyles.Navy, FontAttributes = FontAttributes.Bold, HorizontalOptions = LayoutOptions.Fill };
        SemanticProperties.SetHint(button, $"{text}を開きます");
        button.Clicked += async (_, _) => await action();
        return button;
    }
}
