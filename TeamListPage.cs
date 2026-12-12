using System.Collections.ObjectModel;
using Microsoft.Maui.ApplicationModel;

namespace OneRugbyNavi2;

public sealed class TeamListPage : ContentPage
{
    private readonly TeamCatalogFetcher _catalogFetcher = AppServices.GetRequiredService<TeamCatalogFetcher>();
    private readonly PlayerCatalogLoader _playerCatalogLoader = AppServices.GetRequiredService<PlayerCatalogLoader>();

    private readonly ObservableCollection<TeamGroup> _teamGroups = new();
    private readonly SemaphoreSlim _loadGate = new(1, 1);
    private readonly Label _status = PageStyles.MutedLabel("読み込み中...");

    public TeamListPage()
    {
        Title = "チーム";
        BackgroundColor = PageStyles.Background;
        Shell.SetNavBarIsVisible(this, false);

        var list = new CollectionView
        {
            ItemsSource = _teamGroups,
            IsGrouped = true,
            ItemTemplate = new DataTemplate(CreateTeamCard),
            GroupHeaderTemplate = new DataTemplate(CreateGroupHeader)
        };

        Content = PageStyles.WithBottomNavigation(this, new Grid
        {
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star)
            },
            Children =
            {
                PageStyles.NavigationTitle("チーム一覧"),
                _status.Row(1).Margin(new Thickness(16, 0, 16, 8)),
                list.Row(2)
            }
        }, BottomNavigationSection.Teams);
        PageStyles.ApplyTheme(this);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        if (!await _loadGate.WaitAsync(0)) return;
        try
        {
            _teamGroups.Clear();
            var seasonYear = SeasonCatalog.CurrentSeasonStartYear;
            PlayerCatalogDocument? playerCatalog = null;
            try { playerCatalog = await _playerCatalogLoader.LoadAsync(); } catch (Exception) { }
            var catalog = await _catalogFetcher.GetAsync(seasonYear, playerCatalog);
            var displayTeams = await BuildTeamCardsAsync(catalog.Snapshot, seasonYear, playerCatalog);

            foreach (var division in new[] { "DIV1", "DIV2", "DIV3" })
            {
                var teams = displayTeams
                    .Where(team => string.Equals(team.DivisionCode, division, StringComparison.OrdinalIgnoreCase))
                    .ToArray();
                if (teams.Length > 0)
                {
                    _teamGroups.Add(new TeamGroup(division, teams));
                }
            }

            var seasonLabel = SeasonCatalog.ToSeasonUiLabel(seasonYear.ToString());
            var sourceLabel = catalog.SourceLabel ?? (catalog.UsedFallback
                ? "保存済み/内蔵カタログ"
                : catalog.Snapshot.Readiness == SyncReadiness.Ready ? "公式サイト" : "公式サイト（一部確認）");
            var linkStatus = displayTeams.All(team => team.CanOpenOfficialPage)
                ? ""
                : catalog.SourceLabel == "選手データ配信（確認済み）"
                    ? "（クラブ公式ページ未登録）"
                    : "（公式リンクはネット接続時に取得）";
            var teamCount = _teamGroups.Sum(group => group.Count);
            var catalogStatus = catalog.StatusMessage ??
                (catalog.Snapshot.Readiness == SyncReadiness.Partial ? "チーム一覧全体の確認ができていません。" : "");
            _status.Text = teamCount == 0
                ? $"{seasonLabel}: 公式チーム情報を確認できません"
                : $"{seasonLabel}: {sourceLabel}から{teamCount}チーム{linkStatus}" +
                  (string.IsNullOrWhiteSpace(catalogStatus) ? "" : $"\n{catalogStatus}");
        }
        catch (Exception ex)
        {
            _status.Text = $"読み込みに失敗しました: {ex.Message}";
        }
        finally
        {
            _loadGate.Release();
        }
    }

    private static async Task<IReadOnlyList<TeamCard>> BuildTeamCardsAsync(TeamIndexResult catalog, int seasonYear, PlayerCatalogDocument? playerCatalog)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var cards = await Task.WhenAll(catalog.Teams.Select(async official =>
        {
            var imagePath = ImageAssetCache.GetCachedPath(official.LeagueOneTeamId, official.LogoUrl);
            if (imagePath is null && !string.IsNullOrWhiteSpace(official.LogoUrl))
            {
                var cachedFallback = ImageAssetCache.GetCachedPathForFallback(official.LeagueOneTeamId, official.LogoUrl);
                try
                {
                    imagePath = await ImageAssetCache.FetchAndCacheAsync(
                        official.LogoUrl,
                        official.LeagueOneTeamId,
                        timeout.Token);
                    imagePath ??= cachedFallback;
                }
                catch (OperationCanceledException) when (timeout.IsCancellationRequested)
                {
                    // Keep the verified cached image or initials badge if the batch
                    // cache exceeds the page-load budget.
                    imagePath = cachedFallback;
                }
            }
            else if (imagePath is null)
            {
                imagePath = ImageAssetCache.GetCachedPathForFallback(official.LeagueOneTeamId, null);
            }

            return new TeamCard
            {
                LeagueOneTeamId = official.LeagueOneTeamId,
                TeamName = SeasonCatalog.GetTeamDisplayName(official.TeamName, seasonYear),
                DivisionCode = official.DivisionCode,
                OfficialTeamPageUrl = official.OfficialTeamPageUrl,
                LogoUrl = official.LogoUrl,
                LocalAssetPath = imagePath,
                BundledLogoPath = TeamLogoResolver.GetBundledLogoPath(official.TeamName, seasonYear),
                RegistrationSummary = BuildRegistrationSummary(playerCatalog, official.LeagueOneTeamId)
            };
        }));

        return cards;
    }

    private View CreateTeamCard()
    {
        var logo = new Image { WidthRequest = 56, HeightRequest = 56, Aspect = Aspect.AspectFit };
        logo.SetBinding(Image.SourceProperty, nameof(TeamCard.LogoSource));

        var badge = new Label
        {
            WidthRequest = 56,
            HeightRequest = 56,
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center,
            BackgroundColor = PageStyles.ChipBackground,
            TextColor = PageStyles.Blue,
            FontAttributes = FontAttributes.Bold,
            FontSize = 12
        };
        badge.SetBinding(Label.TextProperty, nameof(TeamCard.BadgeText));
        badge.SetBinding(VisualElement.IsVisibleProperty, nameof(TeamCard.ShowLogoBadge));

        var imageLayer = new Grid { WidthRequest = 56, HeightRequest = 56 };
        imageLayer.Children.Add(badge);
        imageLayer.Children.Add(logo);
        var name = new Label { FontSize = 16, FontAttributes = FontAttributes.Bold, TextColor = PageStyles.Navy, LineBreakMode = LineBreakMode.WordWrap };
        name.SetBinding(Label.TextProperty, nameof(TeamCard.TeamName));
        var summary = new Label { FontSize = 12, TextColor = PageStyles.Muted, LineBreakMode = LineBreakMode.WordWrap };
        summary.SetBinding(Label.TextProperty, nameof(TeamCard.RegistrationSummary));
        var teamInfo = new VerticalStackLayout { Spacing = 4, Children = { name, summary } };

        var row = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star)
            },
            ColumnSpacing = 12,
            Children =
            {
                imageLayer.Column(0),
                teamInfo.Column(1)
            }
        };

        var card = PageStyles.Card(row);
        card.SetBinding(BindableObject.BindingContextProperty, ".");
        var teamTap = new TapGestureRecognizer();
        teamTap.Tapped += async (_, _) =>
        {
            if (card.BindingContext is not TeamCard team) return;
            var selected = await DisplayActionSheetAsync(team.TeamName, "キャンセル", null, "所属選手一覧", "チーム公式HP");
            if (selected == "所属選手一覧")
            {
                var season = SeasonCatalog.CurrentSeasonKey;
                try
                {
                    await Shell.Current.GoToAsync(BottomNavigationRoute.RouteForPlayersTeam(team.LeagueOneTeamId, season, team.TeamName));
                }
                catch (Exception ex)
                {
                    await DisplayAlertAsync("画面を開けません", "所属選手一覧を開けませんでした。もう一度お試しください。", "OK");
                    System.Diagnostics.Debug.WriteLine(ex);
                }
            }
            else if (selected == "チーム公式HP")
            {
                await OpenClubOfficialPageAsync(team.LeagueOneTeamId, team.OfficialTeamPageUrl);
            }
        };
        card.GestureRecognizers.Add(teamTap);
        SemanticProperties.SetHint(card, "タップすると所属選手一覧またはチーム公式HPを選べます");
        return card;
    }

    private static View CreateGroupHeader()
    {
        var heading = new Label
        {
            FontSize = 18,
            FontAttributes = FontAttributes.Bold,
            TextColor = PageStyles.Navy,
            Margin = new Thickness(16, 16, 16, 4)
        };
        heading.SetBinding(Label.TextProperty, nameof(TeamGroup.Title));
        return PageStyles.ThemeSemanticView(heading);
    }

    private static string BuildRegistrationSummary(PlayerCatalogDocument? catalog, string teamId)
    {
        if (catalog is null) return "登録区分: 選手データ未確認";
        var players = catalog.Players.Where(player => player.LifecycleStatus == "active" && player.CurrentTeamId == teamId).ToArray();
        var counts = PlayerRegistrationCategoryLogic.Count(players, catalog, catalog.Season);
        var categories = counts.ByCategory.OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => $"{pair.Key} {pair.Value}人").ToList();
        if (counts.Unverified > 0) categories.Add($"未確認 {counts.Unverified}人");
        if (counts.Conflicts > 0) categories.Add($"競合 {counts.Conflicts}人");
        if (counts.Legacy > 0) categories.Add($"旧区分 {counts.Legacy}人");
        if (counts.Unknown > 0) categories.Add($"未知 {counts.Unknown}人");
        return $"{catalog.Season} · 現所属{counts.ActivePlayers}人 · " + (categories.Count == 0 ? "区分未確認" : string.Join(" / ", categories));
    }

    private async Task OpenClubOfficialPageAsync(string teamId, string teamUrl)
    {
        if (!TeamClubPageLink.TryCreateUri(teamUrl, out var uri))
        {
            try
            {
                var officialCatalog = await _catalogFetcher.GetAsync(SeasonCatalog.CurrentSeasonStartYear);
                teamUrl = officialCatalog.Snapshot.Teams
                    .FirstOrDefault(item => string.Equals(item.LeagueOneTeamId, teamId, StringComparison.Ordinal))?
                    .OfficialTeamPageUrl ?? "";
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync("確認", "チーム公式HPを確認できませんでした。ネット接続を確認して再度お試しください。", "OK");
                System.Diagnostics.Debug.WriteLine(ex);
                return;
            }

            if (!TeamClubPageLink.TryCreateUri(teamUrl, out uri))
            {
                await DisplayAlertAsync("確認", "チーム公式HPを確認できませんでした。ネット接続を確認して再度お試しください。", "OK");
                return;
            }
        }

        try
        {
            await Browser.Default.OpenAsync(uri, BrowserLaunchMode.SystemPreferred);
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("確認", $"クラブ公式ページを開けませんでした。\n{ex.Message}", "OK");
        }
    }

    private sealed class TeamGroup : ObservableCollection<TeamCard>
    {
        public TeamGroup(string title, IEnumerable<TeamCard> teams) : base(teams)
        {
            Title = title;
        }

        public string Title { get; }
    }
}
