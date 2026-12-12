using System.Collections.ObjectModel;

namespace OneRugbyNavi2;

public sealed class PlayersPage : ContentPage, IQueryAttributable
{
    private sealed record SearchState(string Query, string Division, string Team, string Position, string AffiliationType,
        string RegistrationSeason, string RegistrationCategory, bool IncludeFormerPlayers);
    private static SearchState _savedSearch = new("", "", "", "", "", "", "", false);
    private const string AllTeams = "すべてのチーム";
    private const string AllPositions = "すべてのポジション";
    private static readonly (string Label, string Code)[] Divisions =
    [
        ("すべて", ""),
        ("DIV.1", "DIV1"),
        ("DIV.2", "DIV2"),
        ("DIV.3", "DIV3")
    ];
    private static readonly string[] PositionFilters =
    ["PR", "HO", "LO", "FL", "No.8", "SH", "SO", "CTB", "WTB", "FB", "UTB"];
    private const string LastCatalogCheckPreferenceKey = "player-catalog-last-check-utc";
    private const string LastCatalogAutoAttemptPreferenceKey = "player-catalog-last-auto-attempt-utc";
    private static readonly HttpClient CatalogHttpClient = new(new HttpClientHandler { AllowAutoRedirect = false });

    private readonly PlayerCatalogLoader _loader = AppServices.GetRequiredService<PlayerCatalogLoader>();
    private readonly PlayerCatalogUpdateService _updateService = new(
        CatalogHttpClient,
        PlayerCatalogUpdateService.DefaultManifestUri,
        Path.Combine(FileSystem.AppDataDirectory, PlayerCatalogCache.CacheFileName));
    private readonly PlayerCatalogDistributionService _distributionService = AppServices.GetRequiredService<PlayerCatalogDistributionService>();
    private readonly PlayerCatalogPageUpdateState _pageUpdateState = new();
    private readonly ObservableCollection<PlayerRecord> _results = [];
    private readonly SearchBar _searchBar = new()
    {
        Placeholder = "選手名・所属歴・出身校・シーズンを入力",
        TextColor = PageStyles.Navy,
        PlaceholderColor = PageStyles.Muted,
        BackgroundColor = PageStyles.Surface,
        CancelButtonColor = PageStyles.Blue
    };
    private readonly Picker _teamPicker = PageStyles.Picker(AllTeams);
    private readonly Picker _positionPicker = PageStyles.Picker(AllPositions);
    private readonly Button _filterButton = PageStyles.SecondaryButton("絞り込み");
    private readonly Label _filterSummary = PageStyles.MutedLabel("絞り込み条件はありません");
    private readonly Label _catalogStatus = PageStyles.MutedLabel("選手データを読み込み中...");
    private readonly Label _resultCount = new()
    {
        FontSize = 13,
        FontAttributes = FontAttributes.Bold,
        TextColor = PageStyles.Navy,
        VerticalTextAlignment = TextAlignment.Center
    };
    private readonly Label _empty = new()
    {
        Text = "条件に合う選手はいません。\n検索語や絞り込み条件を変えてみてください。",
        TextColor = PageStyles.Muted,
        HorizontalTextAlignment = TextAlignment.Center,
        VerticalTextAlignment = TextAlignment.Center,
        IsVisible = false,
        Margin = new Thickness(32)
    };
    private readonly Button _retryButton = PageStyles.SecondaryButton("再読み込み");
    private readonly Button _updateButton = PageStyles.SecondaryButton("データ更新");
    private readonly ActivityIndicator _updateActivity = new()
    {
        Color = PageStyles.Blue,
        IsVisible = false,
        IsRunning = false,
        WidthRequest = 24,
        HeightRequest = 24,
        VerticalOptions = LayoutOptions.Center
    };
    private readonly Button _clearFiltersButton = PageStyles.SecondaryButton("検索条件をすべて解除");
    private IReadOnlyList<PlayerRecord> _players = [];
    private PlayerSearch.SearchIndex? _searchIndex;
    private CancellationTokenSource? _searchCts;
    private bool _searchInterrupted;
    private int _searchGeneration;
    private string _selectedDivision = "";
    private string _selectedAffiliationType = "";
    private string _selectedRegistrationSeason = "";
    private string _selectedRegistrationCategory = "";
    private string _catalogSeason = "";
    private bool _includeFormerPlayers;
    private bool _loaded;
    private bool _loading;
        private bool _isVisible;
    private bool _updatingFilters;
    private PlayerCatalogDocument? _catalog;
    private string? _pendingCatalogUiStatus;
    private string _requestedTeamId = "";
    private string _requestedSeason = "";
    private string _requestedTeamDisplayName = "";
    private string? _requestedTeamFilterError;
    private bool _requestedTeamFilterPending;
    private bool _requestedTeamFilterInvalid;

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        _requestedTeamId = query.TryGetValue("teamId", out var id) ? Uri.UnescapeDataString(id?.ToString() ?? "") : "";
        _requestedSeason = query.TryGetValue("season", out var season) ? Uri.UnescapeDataString(season?.ToString() ?? "") : "";
        _requestedTeamDisplayName = query.TryGetValue("teamName", out var teamName) ? Uri.UnescapeDataString(teamName?.ToString() ?? "") : "";
        _requestedTeamFilterPending = _requestedTeamId.Length > 0;
        _requestedTeamFilterInvalid = false;
        _requestedTeamFilterError = null;
    }

    public PlayersPage()
    {
        Title = "選手検索";
        BackgroundColor = PageStyles.Background;
        Shell.SetNavBarIsVisible(this, false);
        _selectedDivision = _savedSearch.Division;
        _selectedAffiliationType = _savedSearch.AffiliationType;
        _selectedRegistrationSeason = _savedSearch.RegistrationSeason;
        _selectedRegistrationCategory = _savedSearch.RegistrationCategory;
        _includeFormerPlayers = _savedSearch.IncludeFormerPlayers;
        _searchBar.Text = _savedSearch.Query;
        _searchBar.TextChanged += OnSearchTextChanged;
        _teamPicker.SelectedIndexChanged += OnTeamFilterChanged;
        _positionPicker.SelectedIndexChanged += OnFilterChanged;
        _retryButton.IsVisible = false;
        _clearFiltersButton.IsVisible = false;
        _requestedTeamDisplayName = "";
        _requestedTeamFilterError = null;
        _filterButton.IsEnabled = false;
        _retryButton.Clicked += async (_, _) => await LoadAsync();
        _updateButton.Clicked += async (_, _) => await UpdateCatalogAsync();
        SemanticProperties.SetHint(_updateButton, "GitHubから選手データを確認して更新します");
        _clearFiltersButton.Clicked += (_, _) => ClearFilters();
        _filterButton.Clicked += async (_, _) => await ShowFiltersAsync();

        var list = new CollectionView
        {
            ItemsSource = _results,
            ItemTemplate = new DataTemplate(CreatePlayerCard),
            SelectionMode = SelectionMode.None,
            ItemsLayout = new LinearItemsLayout(ItemsLayoutOrientation.Vertical) { ItemSpacing = 2 },
            Margin = new Thickness(0, 0, 0, 8)
        };

        var filterBar = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
            ColumnSpacing = 8,
            Margin = new Thickness(16, 0, 16, 4),
            Children = { _filterButton.Column(0), _filterSummary.Column(1), _clearFiltersButton.Column(2) }
        };
        var resultHeader = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
            Margin = new Thickness(16, 0, 16, 4),
            Children =
            {
                new VerticalStackLayout
                {
                    Spacing = 0,
                    Children = { _catalogStatus, _resultCount }
                },
                new HorizontalStackLayout
                {
                    Spacing = 6,
                    VerticalOptions = LayoutOptions.Center,
                    Children = { _updateActivity, _updateButton }
                }.Column(1)
            }
        };
        var emptyState = new VerticalStackLayout
        {
            Spacing = 12,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Children = { _empty, _retryButton }
        };

        Content = PageStyles.WithBottomNavigation(this, new Grid
        {
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star),
            },
            Children =
            {
                PageStyles.NavigationTitle("選手検索"),
                new Border
                {
                    BackgroundColor = PageStyles.Surface,
                    Stroke = PageStyles.Stroke,
                    StrokeThickness = 1,
                    StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
                    Padding = new Thickness(8, 0),
                    Margin = new Thickness(16, 0, 16, 4),
                    Content = _searchBar
                }.Row(1),
                filterBar.Row(2),
                resultHeader.Row(3),
                list.Row(4),
                emptyState.Row(4)
            }
        }, BottomNavigationSection.Players);
        PageStyles.ApplyTheme(this);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _isVisible = true;
        _pageUpdateState.SetVisible(true);
        if (_loaded && _pageUpdateState.TryConsumePendingCatalogUiRefresh())
        {
            ApplyUpdatedCatalogToControls();
        }
        if (_loaded && _requestedTeamFilterPending)
        {
            ApplyRequestedTeamFilter();
            _searchInterrupted = false;
            RefreshResults();
        }
        else if (_loaded && _searchInterrupted)
        {
            _searchInterrupted = false;
            RefreshResults();
        }
        if (!_loaded && !_loading) await LoadAsync();
        if (!_isVisible) return;
        if (_loaded && !_pageUpdateState.IsCatalogUpdateInProgress)
        {
            _updateActivity.IsRunning = false;
            _updateActivity.IsVisible = false;
            _updateButton.IsEnabled = true;
        }
        if (_loaded && _updateButton.IsEnabled && !_pageUpdateState.IsCatalogUpdateInProgress && ShouldCheckCatalogAutomatically())
        {
            Preferences.Set(LastCatalogAutoAttemptPreferenceKey, DateTimeOffset.UtcNow.ToString("O"));
            _ = UpdateCatalogAsync(automatic: true);
        }
    }

    private void ApplyRequestedTeamFilter()
    {
        if (_requestedTeamId.Length == 0) return;
        _searchCts?.Cancel();
        _searchBar.TextChanged -= OnSearchTextChanged;
        _searchBar.Text = "";
        _searchBar.TextChanged += OnSearchTextChanged;
        _selectedDivision = "";
        _selectedAffiliationType = "";
        _selectedRegistrationSeason = "";
        _selectedRegistrationCategory = "";
        _includeFormerPlayers = false;
        _requestedTeamFilterError = null;
        if (_loaded)
        {
            var requestedYear = SeasonCatalog.ParseSeasonStartYear(_requestedSeason);
            var catalogYear = SeasonCatalog.ParseSeasonStartYear(_catalogSeason.Split('-')[0]);
            if (requestedYear > 0 && catalogYear > 0 && requestedYear != catalogYear)
            {
                _requestedTeamFilterError = $"チームID {_requestedTeamId} は選択中のシーズンにありません";
                _requestedTeamFilterInvalid = true;
            }
            var matchingPlayers = _requestedTeamFilterInvalid ? Array.Empty<PlayerRecord>() : _players.Where(player => player.LifecycleStatus == "active" &&
                    player.CurrentTeamId == _requestedTeamId &&
                    !string.IsNullOrEmpty(player.CurrentTeamName))
                .ToArray();
            var names = matchingPlayers.Select(player => player.CurrentTeamDisplayName).Distinct(StringComparer.Ordinal).ToArray();
            if (!_requestedTeamFilterInvalid && names.Length == 1)
            {
                var team = names[0];
                _requestedTeamDisplayName = team;
                _updatingFilters = true;
                _selectedDivision = matchingPlayers[0].Division;
                PopulateTeamPicker();
                var match = _teamPicker.ItemsSource.Cast<string>().FirstOrDefault(option => option == team);
                _teamPicker.SelectedIndex = match is null ? 0 : _teamPicker.ItemsSource.IndexOf(match);
                _updatingFilters = false;
            }
            else if (!_requestedTeamFilterInvalid && names.Length == 0 && !string.IsNullOrWhiteSpace(_requestedTeamDisplayName))
            {
                // The team catalog may list a current team with no active roster rows.
                // Keep the exact ID filter and show a legitimate empty result.
            }
            else if (!_requestedTeamFilterInvalid)
            {
                _requestedTeamFilterError = $"チームID {_requestedTeamId} の選手を確認できません";
                _requestedTeamFilterInvalid = true;
            }
        }
        _savedSearch = new SearchState("", "", "", "", "", "", "", false);
        _requestedSeason = "";
        _requestedTeamFilterPending = false;
    }

    protected override void OnDisappearing()
    {
            _isVisible = false;
        _pageUpdateState.SetVisible(false);
        _savedSearch = new SearchState(
            _searchBar.Text ?? "", _selectedDivision,
            _loaded ? _teamPicker.SelectedItem as string ?? "" : _savedSearch.Team,
            _loaded ? _positionPicker.SelectedItem as string ?? "" : _savedSearch.Position,
            _selectedAffiliationType, _selectedRegistrationSeason, _selectedRegistrationCategory, _includeFormerPlayers);
        _searchCts?.Cancel();
        _searchInterrupted = true;
        base.OnDisappearing();
    }

    private async Task LoadAsync()
    {
        if (!_pageUpdateState.TryBeginInitialLoad()) return;
        _loading = true;
        _updateButton.IsEnabled = false;
        _retryButton.IsVisible = false;
        _catalogStatus.Text = "選手データを読み込み中...";
        try
        {
            var catalog = await _loader.LoadAsync();
            _catalog = catalog;
            _players = catalog.Players;
            _searchIndex = PlayerSearch.CreateIndex(_players);
            _catalogSeason = catalog.Season;
            _loaded = true;
            if (_selectedRegistrationSeason.Length > 0 && !_players.SelectMany(player => player.RegistrationCategories ?? [])
                    .Any(category => category.Season == _selectedRegistrationSeason))
                _selectedRegistrationSeason = "";
            _filterButton.IsEnabled = true;
            PopulateTeamPicker();
            _updatingFilters = true;
            if (_savedSearch.Team.Length > 0)
            {
                var seasonYear = SeasonCatalog.ParseSeasonStartYear(catalog.Season.Split('-')[0]);
                var teamOptions = _teamPicker.ItemsSource.Cast<string>();
                var matchingTeam = teamOptions.FirstOrDefault(team =>
                    SeasonCatalog.AreSameTeamName(team, _savedSearch.Team, seasonYear));
                _teamPicker.SelectedIndex = matchingTeam is null ? 0 : _teamPicker.ItemsSource.IndexOf(matchingTeam);
            }
            if (_savedSearch.Position.Length > 0)
                _positionPicker.SelectedIndex = Math.Max(Array.IndexOf(_positionPicker.ItemsSource.Cast<string>().ToArray(), _savedSearch.Position), 0);
            _updatingFilters = false;
            if (_requestedTeamFilterPending && _isVisible) ApplyRequestedTeamFilter();
            _searchInterrupted = !_isVisible;
            if (_isVisible)
            {
                if (_requestedTeamFilterPending)
                {
                    ApplyRequestedTeamFilter();
                    RefreshResults();
                }
                else RefreshResults();
            }
            _catalogStatus.Text = BuildCatalogStatus(catalog);
        }
        catch (Exception ex)
        {
            if (_isVisible)
            {
                _catalogStatus.Text = $"選手データを読み込めませんでした: {ex.Message}";
                _resultCount.Text = "";
                _empty.IsVisible = false;
                _retryButton.IsVisible = true;
            }
        }
        finally
        {
            _loading = false;
            _pageUpdateState.CompleteInitialLoad();
            if (_isVisible) _updateButton.IsEnabled = true;
        }
    }

    private async Task UpdateCatalogAsync(bool automatic = false)
    {
        if (!_updateButton.IsEnabled || !_pageUpdateState.TryBeginCatalogUpdate()) return;
        _updateButton.IsEnabled = false;
        _updateActivity.IsVisible = true;
        _updateActivity.IsRunning = true;
        var v2Unavailable = false;
        if (!automatic) _catalogStatus.Text = "GitHubから選手データを確認しています...";

        try
        {
            PlayerCatalogUpdateResult result;
            try
            {
                result = await _distributionService.UpdateAsync();
            }
            catch (PlayerCatalogDistributionUnavailableException)
            {
                v2Unavailable = true;
                var v2CachePath = Path.Combine(FileSystem.AppDataDirectory, "player-data-v2");
                if (PlayerCatalogDistributionService.WasV2Installed(v2CachePath) ||
                    (await PlayerCatalogDistributionService.LoadCachedCatalogAsync(v2CachePath)) is not null)
                    throw;
                var bundledManifestJson = await PlayerCatalogLoader.LoadBundledManifestJsonAsync();
                var bundledCatalogJson = await PlayerCatalogLoader.LoadBundledCatalogJsonAsync();
                result = await _updateService.UpdateAsync(bundledManifestJson, bundledCatalogJson);
            }
            Preferences.Set(LastCatalogCheckPreferenceKey, result.CheckedAtUtc.ToString("O"));
            _catalog = result.Catalog;
            _players = result.Catalog.Players;
            _searchIndex = PlayerSearch.CreateIndex(_players);
            _catalogSeason = result.Catalog.Season;
            _loaded = true;
            var checkedAt = result.CheckedAtUtc.ToLocalTime().ToString("yyyy/M/d H:mm");
            _pendingCatalogUiStatus = $"{result.Catalog.Season}シーズン · 全{_players.Count:N0}人 · " +
                (result.Catalog.DistributionRevision is int revision ? $"v{revision} · " : "") + $"{checkedAt} · " +
                PlayerCatalogUpdateStatus.SuccessMessage(result, v2Unavailable);
            _catalogStatus.TextColor = PageStyles.Muted;
            PageStyles.ThemeSemanticView(_catalogStatus);
            if (_isVisible) ApplyUpdatedCatalogToControls();
        }
        catch (Exception ex)
        {
            _pendingCatalogUiStatus = PlayerCatalogUpdateStatus.ErrorMessage(ex, v2Unavailable);
            _catalogStatus.TextColor = ex is PlayerCatalogNotNewerException or PlayerCatalogRevisionRollbackException or PlayerCatalogDistributionUnavailableException
                ? PageStyles.WarningText
                : PageStyles.ErrorText;
            PageStyles.ThemeSemanticView(_catalogStatus);
            if (_isVisible) _catalogStatus.Text = _pendingCatalogUiStatus;
        }
        finally
        {
            var canApplyUi = _pageUpdateState.CompleteCatalogUpdate();
            if (canApplyUi)
            {
                _updateActivity.IsRunning = false;
                _updateActivity.IsVisible = false;
                _updateButton.IsEnabled = true;
            }
        }
    }

    private void ApplyUpdatedCatalogToControls()
    {
        _filterButton.IsEnabled = true;
        if (_selectedDivision.Length > 0 && !_players.Any(player => player.Division == _selectedDivision))
            _selectedDivision = "";
        if (_selectedAffiliationType.Length > 0 &&
            !_players.Any(player => (player.TeamHistory ?? []).Any(history => history is not null && history.Type == _selectedAffiliationType)))
            _selectedAffiliationType = "";
        PopulateTeamPicker();
        if (_positionPicker.SelectedItem is string position && position != AllPositions &&
            !_players.Any(player => HasPosition(player, position)))
            _positionPicker.SelectedIndex = 0;
        RefreshResults();
        if (_pendingCatalogUiStatus is not null) _catalogStatus.Text = _pendingCatalogUiStatus;
        _pendingCatalogUiStatus = null;
    }

    private static bool ShouldCheckCatalogAutomatically()
    {
        var lastCheck = Preferences.Get(LastCatalogCheckPreferenceKey, "");
        if (DateTimeOffset.TryParse(lastCheck, out var checkedAt) && DateTimeOffset.UtcNow - checkedAt < TimeSpan.FromHours(24))
            return false;
        var lastAttempt = Preferences.Get(LastCatalogAutoAttemptPreferenceKey, "");
        return !DateTimeOffset.TryParse(lastAttempt, out var attemptedAt) || DateTimeOffset.UtcNow - attemptedAt >= TimeSpan.FromMinutes(30);
    }

    private static string BuildCatalogStatus(PlayerCatalogDocument catalog)
    {
        if (catalog.DistributionRevision is int revision)
            return $"{catalog.Season}シーズン · v{revision} · 全{catalog.Players.Count:N0}人 · データ配信版";
        var lastCheck = Preferences.Get(LastCatalogCheckPreferenceKey, "");
        if (DateTimeOffset.TryParse(lastCheck, out var checkedAt))
            return $"{catalog.Season}シーズン · 全{catalog.Players.Count:N0}人 · 最終確認 {checkedAt.ToLocalTime():yyyy/M/d H:mm}";
        return $"{catalog.Season}シーズン · 全{catalog.Players.Count:N0}人";
    }

    private void PopulateTeamPicker()
    {
        var selectedTeam = _teamPicker.SelectedItem as string;
        var teams = _players
            .Where(player => player.LifecycleStatus == "active")
            .Where(player => _selectedDivision.Length == 0 || player.Division == _selectedDivision)
            .Select(player => player.CurrentTeamDisplayName)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(name => name, StringComparer.CurrentCulture)
            .ToArray();

        _updatingFilters = true;
        var teamOptions = new[] { AllTeams }.Concat(teams).ToArray();
        _teamPicker.ItemsSource = teamOptions;
        var keepSelection = selectedTeam is not null && teams.Contains(selectedTeam, StringComparer.Ordinal);
        _teamPicker.SelectedIndex = keepSelection ? Array.IndexOf(teamOptions, selectedTeam) : 0;
        if (_positionPicker.ItemsSource is null)
        {
            _positionPicker.ItemsSource = new[] { AllPositions }.Concat(PositionFilters).ToArray();
            _positionPicker.SelectedIndex = 0;
        }
        _updatingFilters = false;
    }

    private async void OnSearchTextChanged(object? sender, TextChangedEventArgs e)
    {
        _searchCts?.Cancel();
        _searchCts?.Dispose();
        _searchCts = new CancellationTokenSource();
        var token = _searchCts.Token;
        var generation = Interlocked.Increment(ref _searchGeneration);
        try
        {
            await Task.Delay(200, token);
            await RefreshResultsAsync(token, generation);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
    }

    private void OnFilterChanged(object? sender, EventArgs e)
    {
        if (!_updatingFilters) RefreshResults();
    }

    private void OnTeamFilterChanged(object? sender, EventArgs e)
    {
        if (_updatingFilters) return;
        _requestedTeamId = "";
        _requestedTeamFilterInvalid = false;
        _requestedTeamDisplayName = "";
        _requestedTeamFilterError = null;
        RefreshResults();
    }

    private void RefreshResults()
    {
        _searchCts?.Cancel();
        _searchCts?.Dispose();
        _searchCts = new CancellationTokenSource();
        var generation = Interlocked.Increment(ref _searchGeneration);
        _ = RefreshResultsAsync(_searchCts.Token, generation);
    }

    private async Task RefreshResultsAsync(CancellationToken cancellationToken, int generation)
    {
        if (cancellationToken.IsCancellationRequested || generation != Volatile.Read(ref _searchGeneration)) return;
        if (_players.Count == 0)
        {
            _results.Clear();
            _resultCount.Text = "";
            _empty.Text = _loaded
                ? "このシーズンの選手データはまだありません。"
                : "選手データを読み込めませんでした。再読み込みしてください。";
            _empty.IsVisible = _loaded;
            _clearFiltersButton.IsVisible = false;
            return;
        }

        var team = _teamPicker.SelectedItem as string;
        var position = _positionPicker.SelectedItem as string;
        var registrationSeason = string.IsNullOrWhiteSpace(_selectedRegistrationSeason) ? _catalogSeason : _selectedRegistrationSeason;
        var index = _searchIndex ?? PlayerSearch.CreateIndex(_players);
        var query = _searchBar.Text;
        var division = _selectedDivision;
        var affiliation = _selectedAffiliationType;
        var category = _selectedRegistrationCategory;
        var includeFormer = _includeFormerPlayers;
        var requestedTeamId = _requestedTeamId;
        var requestedTeamFilterInvalid = _requestedTeamFilterInvalid;
        var catalog = _catalog;
        PlayerRecord[] matches;
        try
        {
            matches = await Task.Run(() => PlayerSearch.Search(index, query)
                .Where(player => includeFormer || player.LifecycleStatus == "active")
                .Where(player => !requestedTeamFilterInvalid && (requestedTeamId.Length == 0 || player.CurrentTeamId == requestedTeamId))
                .Where(player => division.Length == 0 || player.Division == division)
                .Where(player => string.IsNullOrWhiteSpace(team) || team == AllTeams || player.CurrentTeamDisplayName == team)
                .Where(player => string.IsNullOrWhiteSpace(position) || position == AllPositions || HasPosition(player, position))
                .Where(player => string.IsNullOrEmpty(affiliation) ||
                    (player.TeamHistory ?? []).Any(history => history is not null && history.Type == affiliation))
                .Where(player => category.Length == 0 ||
                    (catalog is null
                        ? PlayerRegistrationCategoryLogic.Matches(player, registrationSeason, category)
                        : PlayerRegistrationCategoryLogic.Matches(player, catalog, registrationSeason, category)))
                .OrderBy(player => string.IsNullOrWhiteSpace(player.NameJa) ? player.NameEn : player.NameJa, StringComparer.CurrentCultureIgnoreCase)
                .ToArray(), cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { return; }
        catch (Exception ex)
        {
            if (!cancellationToken.IsCancellationRequested && generation == Volatile.Read(ref _searchGeneration))
                _catalogStatus.Text = "検索を更新できませんでした。条件を変えて再試行してください。";
            System.Diagnostics.Debug.WriteLine(ex);
            return;
        }
        if (cancellationToken.IsCancellationRequested || generation != Volatile.Read(ref _searchGeneration)) return;

        _empty.Text = "条件に合う選手はいません。\n検索語や絞り込み条件を変えてみてください。";
        _results.Clear();
        foreach (var player in matches) _results.Add(player);
        _resultCount.Text = $"{matches.Length:N0}人を表示";
        var activeFilters = ActiveFilterCount();
        _filterButton.Text = activeFilters == 0 ? "絞り込み" : $"絞り込み ({activeFilters})";
        _filterSummary.Text = BuildFilterSummary();
        _empty.IsVisible = matches.Length == 0;
        _clearFiltersButton.IsVisible = HasActiveFilters();
        if (_requestedTeamFilterError is not null)
        {
            _empty.Text = _requestedTeamFilterError;
            _empty.IsVisible = true;
            _resultCount.Text = "絞り込み先の選手データを確認できませんでした";
            _clearFiltersButton.IsVisible = true;
        }
    }

    private bool HasActiveFilters()
        => !string.IsNullOrWhiteSpace(_searchBar.Text) ||
           _selectedDivision.Length > 0 ||
           _selectedAffiliationType.Length > 0 ||
           _selectedRegistrationSeason.Length > 0 || _selectedRegistrationCategory.Length > 0 || _includeFormerPlayers ||
           _requestedTeamId.Length > 0 ||
           (_teamPicker.SelectedItem is string team && team != AllTeams) ||
           (_positionPicker.SelectedItem is string position && position != AllPositions);

    private void ClearFilters()
    {
        _searchBar.Text = "";
        _selectedDivision = "";
        _selectedAffiliationType = "";
        _selectedRegistrationSeason = "";
        _selectedRegistrationCategory = "";
        _includeFormerPlayers = false;
        _requestedTeamId = "";
        _requestedTeamFilterPending = false;
        _requestedTeamFilterInvalid = false;
        _requestedSeason = "";
        _requestedTeamDisplayName = "";
        _requestedTeamFilterError = null;
        _updatingFilters = true;
        PopulateTeamPicker();
        _teamPicker.SelectedIndex = 0;
        _positionPicker.SelectedIndex = 0;
        _updatingFilters = false;
        RefreshResults();
    }

    private int ActiveFilterCount()
        => (!string.IsNullOrWhiteSpace(_searchBar.Text) ? 1 : 0) +
           (_selectedDivision.Length > 0 ? 1 : 0) + (_selectedAffiliationType.Length > 0 ? 1 : 0) +
           (_selectedRegistrationSeason.Length > 0 ? 1 : 0) + (_selectedRegistrationCategory.Length > 0 ? 1 : 0) + (_includeFormerPlayers ? 1 : 0) +
           (_requestedTeamId.Length > 0 ? 1 : 0) +
           (_teamPicker.SelectedItem is string team && team != AllTeams ? 1 : 0) +
           (_positionPicker.SelectedItem is string position && position != AllPositions ? 1 : 0);

    private string BuildFilterSummary()
    {
        var values = new List<string>();
        if (!string.IsNullOrWhiteSpace(_searchBar.Text)) values.Add($"検索: {_searchBar.Text.Trim()}");
        if (_selectedDivision.Length > 0) values.Add(Divisions.First(item => item.Code == _selectedDivision).Label);
        if (_requestedTeamId.Length > 0 && !string.IsNullOrWhiteSpace(_requestedTeamDisplayName)) values.Add(_requestedTeamDisplayName);
        if (_teamPicker.SelectedItem is string team && team != AllTeams) values.Add(team);
        if (_positionPicker.SelectedItem is string position && position != AllPositions) values.Add(position);
        if (_selectedAffiliationType.Length > 0)
            values.Add(_selectedAffiliationType switch { "university" => "大学歴あり", "highSchool" => "高校歴あり", _ => "クラブ歴あり" });
        if (_selectedRegistrationSeason.Length > 0) values.Add(_selectedRegistrationSeason);
        if (_selectedRegistrationCategory.Length > 0) values.Add(_selectedRegistrationCategory switch { "unverified" => "カテゴリ未確認", "conflict" => "カテゴリ競合", var code => $"カテゴリ{code}" });
        if (_includeFormerPlayers) values.Add("過去選手を含む");
        return values.Count == 0 ? "絞り込み条件はありません" : string.Join(" · ", values);
    }

    private async Task ShowFiltersAsync()
    {
        var selection = new PlayerFilterSelection(
            _selectedDivision,
            _teamPicker.SelectedItem as string is { } team && team != AllTeams ? team : "",
            _positionPicker.SelectedItem as string is { } position && position != AllPositions ? position : "",
            _selectedAffiliationType, _selectedRegistrationSeason, _selectedRegistrationCategory, _includeFormerPlayers);
        await Navigation.PushModalAsync(new NavigationPage(new PlayerFiltersPage(_catalog ?? new PlayerCatalogDocument { Season = _catalogSeason, Players = _players.ToList() }, selection, selected =>
        {
            var selectedTeamName = string.IsNullOrEmpty(selected.Team) ? AllTeams : selected.Team;
            if (!string.Equals(_teamPicker.SelectedItem as string ?? AllTeams, selectedTeamName, StringComparison.Ordinal))
            {
                _requestedTeamId = "";
                _requestedTeamFilterInvalid = false;
                _requestedTeamDisplayName = "";
                _requestedTeamFilterError = null;
            }
            _selectedDivision = selected.Division;
            _selectedAffiliationType = selected.AffiliationType;
            _selectedRegistrationSeason = selected.RegistrationSeason;
            _selectedRegistrationCategory = selected.RegistrationCategory;
            _includeFormerPlayers = selected.IncludeFormerPlayers;
            _updatingFilters = true;
            PopulateTeamPicker();
            _teamPicker.SelectedIndex = string.IsNullOrEmpty(selected.Team) ? 0 :
                Math.Max(Array.IndexOf(_teamPicker.ItemsSource.Cast<string>().ToArray(), selected.Team), 0);
            _positionPicker.SelectedIndex = string.IsNullOrEmpty(selected.Position) ? 0 :
                Math.Max(Array.IndexOf(_positionPicker.ItemsSource.Cast<string>().ToArray(), selected.Position), 0);
            _updatingFilters = false;
            RefreshResults();
        })));
    }

    internal static bool HasPosition(PlayerRecord player, string position)
        => PlayerPositionMatcher.HasPosition(player, position);

    internal static string PositionBadgeFor(PlayerRecord player)
        => PositionFilters.FirstOrDefault(position => HasPosition(player, position)) ?? "選手";

    internal static string HistoryTypeLabel(string? type)
        => type switch { "university" => "大学", "highSchool" => "高校", _ => "クラブ" };

    private View CreatePlayerCard()
    {
        var mainPosition = new Label
        {
            FontSize = 12,
            FontAttributes = FontAttributes.Bold,
            TextColor = PageStyles.Blue,
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center
        };
        mainPosition.SetBinding(Label.TextProperty, new Binding(".", converter: new PositionBadgeConverter()));
        var badge = new Border
        {
            WidthRequest = 50,
            HeightRequest = 50,
            BackgroundColor = PageStyles.ChipBackground,
            Stroke = Colors.Transparent,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 14 },
            Content = mainPosition
        };

        var name = new Label { FontSize = 16, FontAttributes = FontAttributes.Bold, TextColor = PageStyles.Navy, LineBreakMode = LineBreakMode.TailTruncation };
        name.SetBinding(Label.TextProperty, new Binding(".", converter: new PlayerDisplayNameConverter()));
        var englishName = new Label { FontSize = 11, TextColor = PageStyles.Muted, LineBreakMode = LineBreakMode.TailTruncation };
        englishName.SetBinding(Label.TextProperty, nameof(PlayerRecord.NameEn));
        englishName.SetBinding(IsVisibleProperty, new Binding(nameof(PlayerRecord.NameEn), converter: new NonEmptyStringConverter()));
        var meta = new Label { FontSize = 12, TextColor = PageStyles.Text, LineBreakMode = LineBreakMode.WordWrap };
        meta.SetBinding(Label.TextProperty, new Binding(".", converter: new PlayerMetadataConverter()));
        var registration = new Label { FontSize = 12, FontAttributes = FontAttributes.Bold, TextColor = PageStyles.Blue, LineBreakMode = LineBreakMode.WordWrap };
        registration.SetBinding(Label.TextProperty, new Binding(".", converter: new PlayerRegistrationCategoryConverter(() => _catalogSeason, () => _catalog)));
        var previous = new Label { FontSize = 11, TextColor = PageStyles.Muted, LineBreakMode = LineBreakMode.TailTruncation };
        previous.SetBinding(Label.TextProperty, new Binding(".", converter: new PlayerPastTeamsConverter()));
        previous.SetBinding(IsVisibleProperty, new Binding(".", converter: new PlayerHasPastTeamsConverter()));

        var details = new VerticalStackLayout { Spacing = 2, Children = { name, englishName, meta, registration, previous } };
        var row = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 12,
            VerticalOptions = LayoutOptions.Center,
            Children = { badge.Column(0), details.Column(1) }
        };
        var card = PageStyles.Card(row);
        card.Padding = 12;
        card.SetBinding(BindableObject.BindingContextProperty, ".");
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) =>
        {
            if (card.BindingContext is PlayerRecord player) await ShowPlayerAsync(player);
        };
        card.GestureRecognizers.Add(tap);
        SemanticProperties.SetHint(card, "タップして選手プロフィールと出典を表示");
        return card;
    }

    private async Task ShowPlayerAsync(PlayerRecord player)
    {
        await Navigation.PushModalAsync(new NavigationPage(new PlayerDetailPage(player)));
    }
}

internal sealed class PlayerDisplayNameConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
        => value is PlayerRecord player ? (string.IsNullOrWhiteSpace(player.NameJa) ? player.NameEn : player.NameJa) : "";
    public object ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) => throw new NotSupportedException();
}

internal sealed class PlayerRegistrationCategoryConverter(Func<string> seasonProvider, Func<PlayerCatalogDocument?> catalogProvider) : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
        => value is PlayerRecord player
            ? catalogProvider() is { } catalog
                ? PlayerRegistrationCategoryLogic.Resolve(player, catalog, seasonProvider()).DisplayLabel
                : PlayerRegistrationCategoryLogic.Resolve(player, seasonProvider()).DisplayLabel
            : "カテゴリ未確認";
    public object ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
        => throw new NotSupportedException();
}

internal sealed class PlayerMetadataConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
        => value is PlayerRecord player ? $"{player.CurrentTeamDisplayName} · {string.Join(" / ", player.Positions ?? [])}" : "";
    public object ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) => throw new NotSupportedException();
}

internal sealed class PositionBadgeConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
        => value is PlayerRecord player ? PlayersPage.PositionBadgeFor(player) : "選手";
    public object ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) => throw new NotSupportedException();
}

internal sealed class PlayerPastTeamsConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
    {
        var pastTeams = GetPastTeams(value);
        return pastTeams.Length > 0 ? $"前所属: {string.Join("、", pastTeams)}" : "";
    }
    internal static string[] GetPastTeams(object? value)
        => value is PlayerRecord player
            ? PlayerTeamHistoryDisplayGroup.Create(player)
                .Where(group => group.Type != "club" ||
                    !group.Stints.Any(history => history.TeamId == player.CurrentTeamId || history.TeamName == player.CurrentTeamName))
                .OrderByDescending(group => group.Stints.Max(history => SeasonYear(
                    string.IsNullOrWhiteSpace(history.FromSeason) ? history.ToSeason : history.FromSeason)))
                .Select(group => $"{PlayersPage.HistoryTypeLabel(group.Type)} {group.TeamName} ({group.Periods})")
                .Take(2).ToArray()
            : [];
    private static int SeasonYear(string? season)
        => !string.IsNullOrWhiteSpace(season) && int.TryParse(season.AsSpan(0, Math.Min(4, season.Length)), out var year) ? year : 0;
    public object ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) => throw new NotSupportedException();
}

internal sealed class PlayerHasPastTeamsConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
        => PlayerPastTeamsConverter.GetPastTeams(value).Length > 0;
    public object ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) => throw new NotSupportedException();
}

internal sealed class NonEmptyStringConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
        => value is string text && !string.IsNullOrWhiteSpace(text);
    public object ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) => throw new NotSupportedException();
}
