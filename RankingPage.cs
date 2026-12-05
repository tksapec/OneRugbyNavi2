namespace OneRugbyNavi2;

public sealed class RankingPage : ContentPage
{
    private readonly WebView _rankingView;
    private readonly Label _status;
    private readonly Button _retryButton;
    private bool _loaded;

    public RankingPage()
    {
        Title = "公式ランキング";
        BackgroundColor = PageStyles.Background;
        Shell.SetNavBarIsVisible(this, false);

        _status = PageStyles.MutedLabel("League One公式ランキングを読み込んでいます。");
        _retryButton = PageStyles.SecondaryButton("再読み込み");
        _retryButton.IsVisible = false;
        _retryButton.Clicked += (_, _) => LoadRanking();
        _rankingView = new WebView
        {
            BackgroundColor = Colors.White,
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Fill
        };
        _rankingView.Navigated += (_, e) =>
        {
            var succeeded = e.Result == WebNavigationResult.Success;
            _status.Text = succeeded
                ? "公式ページ内でDivision・シーズン・ランキング項目を選択できます。"
                : "公式ランキングを読み込めませんでした。通信状態を確認してください。";
            _retryButton.IsVisible = !succeeded;
        };
        _rankingView.Navigating += (_, e) =>
        {
            if (OfficialRankingUrl.IsAllowedNavigation(e.Url)) return;
            e.Cancel = true;
            _status.Text = "安全な公式HTTPSページ以外への移動を停止しました。";
        };

        Content = PageStyles.WithBottomNavigation(this, new Grid
        {
            RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star) },
            Children =
            {
                new VerticalStackLayout
                {
                    Spacing = 4,
                    Children =
                    {
                        PageStyles.NavigationBackTitle("公式ランキング"),
                        _status.Margin(new Thickness(16, 0, 16, 4)),
                        _retryButton.Margin(new Thickness(16, 0, 16, 8))
                    }
                },
                _rankingView.Row(1)
            }
        }, BottomNavigationSection.More);
        PageStyles.ApplyTheme(this);
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (_loaded) return;
        LoadRanking();
    }

    private void LoadRanking()
    {
        _retryButton.IsVisible = false;
        _status.Text = "League One公式ランキングを読み込んでいます。";
        if (_loaded)
        {
            _rankingView.Reload();
            return;
        }
        var seasonYear = SeasonCatalog.CurrentSeasonStartYear;
        _rankingView.Source = new UrlWebViewSource { Url = OfficialRankingUrl.ForSeason(seasonYear) };
        _loaded = true;
    }
}
