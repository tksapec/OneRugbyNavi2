using System;
using System.Linq;
using System.Collections.Specialized;
using System.Globalization;
using System.Threading.Tasks;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;

namespace OneRugbyNavi2
{
    public partial class MainPage : ContentPage
    {
        private readonly ScheduleViewModel _vm = new(TeamLogoResolver.GetLogoPath);
        private readonly System.Collections.ObjectModel.ObservableCollection<ScheduleDateGroup> _scheduleDateGroups = new();

        private const string FetchFailedMessage = "試合日程を取得できませんでした。通信状態または公式サイトの構造を確認してください。";
        private const string FetchedOfficialScheduleMessage = "Webから最新の日程を取得しました。";
        private const string ShowingScheduleCacheMessage = "通信に失敗したため、前回取得した試合日程を表示しています。";
        private const string PartialFailureMessage = "\u4E00\u90E8\u306EDivision\u306E\u53D6\u5F97\u307E\u305F\u306F\u7D50\u679C\u88DC\u5B8C\u306B\u5931\u6557\u3057\u307E\u3057\u305F\u3002\u8868\u793A\u3067\u304D\u308B\u30C7\u30FC\u30BF\u3092\u8868\u793A\u3057\u3066\u3044\u307E\u3059\u3002";
        private const string RefreshSuccessMessage = "\u6700\u65B0\u30C7\u30FC\u30BF\u3092\u53D6\u5F97\u3057\u307E\u3057\u305F\u3002";
        private const string ShowingCacheMessage = "\u524D\u56DE\u53D6\u5F97\u30C7\u30FC\u30BF\u3092\u8868\u793A\u3057\u3066\u3044\u307E\u3059";
        private const string FavoriteTeamsKey = "FavoriteTeams.v2";
        private const string LegacyFavoriteTeamKey = "FavoriteTeam";
        private const string NoFavoriteMatchMessage = "このシーズンの日程にお気に入りチームが見つかりません。";

        private bool _hasInitialized;
        private bool _isRefreshing;
        private long _refreshGeneration;
        private CancellationTokenSource? _refreshCts;
        private bool _groupRefreshQueued;
        private bool _suppressPickerEvents;
        private bool _isShowingCache;
        private bool _isFilterExpanded;
        private bool _teamFilterManuallySelected;
        private bool _isFavoriteFilterActive;
        private string? _lastMessage;
        private System.Collections.Generic.IReadOnlyList<string> _favoriteTeams = Array.Empty<string>();
        private string _databaseBuildTimestampText = "-";
        private string _selectedSeasonKey = "";
        private string _selectedSeasonLabel = "";
        private string? _dataConsistencyWarning;
        private readonly System.Collections.Generic.List<ScheduleFetcher.SeasonOption> _seasonOptions = new();
        private CancellationTokenSource? _messageHideCts;
#if ANDROID
        private AndroidX.RecyclerView.Widget.RecyclerView? _divisionSwipeRecyclerView;
        private AndroidX.RecyclerView.Widget.RecyclerView.SimpleOnItemTouchListener? _divisionSwipeTouchListener;
#endif

        public MainPage()
        {
            InitializeComponent();
            var scheduleLayout = Content;
            Content = null;
            Content = PageStyles.WithBottomNavigation(
                this,
                scheduleLayout,
                BottomNavigationSection.Schedule,
                moreAction: OnInfoMenuAsync);
            PageStyles.ApplyTheme(this);
#if ANDROID
            list.HandlerChanged += OnScheduleListHandlerChanged;
#endif

            UpdateSeasonTitle();

            list.IsGrouped = true;
            list.ItemsSource = _scheduleDateGroups;
            _vm.FilteredItems.CollectionChanged += OnFilteredItemsChanged;
            RefreshScheduleDateGroups();
            periodPicker.ItemsSource = new[] { "\u3059\u3079\u3066", "\u4ECA\u5F8C\u306E\u8A66\u5408", "\u904E\u53BB\u306E\u8A66\u5408", "\u672C\u65E5", "\u8A66\u5408\u7D50\u679C" };
            periodPicker.SelectedIndex = 0;
            LoadFavoriteTeams();
            UpdateFavoriteUi();
            UpdateScopeVisual();
            UpdateTabVisual(1);
            RefreshCategoryTabs();
            UpdateEmptyState();
            UpdateFilterPanelUi();
            UpdateFilterSummaryUi();
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();

            if (_hasInitialized)
            {
                ApplyScoreVisibilityPreference();
                var previousFavorites = _favoriteTeams.ToArray();
                LoadFavoriteTeams();
                UpdateFavoriteUi();
                if (!previousFavorites.SequenceEqual(_favoriteTeams, StringComparer.Ordinal) && _isFavoriteFilterActive)
                {
                    if (_favoriteTeams.Count == 0)
                    {
                        ExitFavoriteFilterMode();
                    }
                    else
                    {
                        _vm.FavoriteTeamFilters = _favoriteTeams.ToArray();
                        _vm.ShowFavoritesAcrossDivisions = true;
                    }
                    _vm.ApplyFilters();
                    RefreshPickers(preserveSelection: true);
                    ScrollScheduleToStart();
                    UpdateEmptyState();
                    UpdateFilterSummaryUi();
                }

                return;
            }

            _hasInitialized = true;
            _ = InitAsync();
        }

        private async Task InitAsync()
        {
            var generation = Interlocked.Increment(ref _refreshGeneration);
            try
            {
                var key = SeasonCatalog.CurrentSeasonKey;
                var cache = await ScheduleCacheStore.LoadAsync(key, SeasonCatalog.ToSeasonLabel(key));
                if (generation != Volatile.Read(ref _refreshGeneration)) return;
                if (cache is not null)
                {
                    _selectedSeasonKey = cache.SeasonKey;
                    _selectedSeasonLabel = cache.SeasonLabel;
                    _vm.SetItems(cache.Div1, cache.Div2, cache.Div3, cache.Replacement, cache.Other);
                    ApplyScoreVisibilityPreference();
                    _vm.ApplyFilters();
                    _isShowingCache = true;
                    _databaseBuildTimestampText = cache.LastUpdated == DateTimeOffset.MinValue ? "-" : cache.LastUpdated.ToLocalTime().ToString("yyyy/MM/dd HH:mm");
                    SetMessage(cache.SyncStatuses.Values.Any(status => status.ItemCount == 0 && status.LastSuccessAtUtc.HasValue)
                        ? "前回取得した日程を表示中（試合がないカテゴリを含みます）"
                        : "前回取得した試合日程を表示中", true, autoHide: false);
                    RefreshCategoryTabs();
                    RefreshPickers(preserveSelection: false);
                    UpdateSeasonTitle();
                    UpdateEmptyState();
                }
            }
            catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException or InvalidDataException or Microsoft.Data.Sqlite.SqliteException) { }
            if (generation != Volatile.Read(ref _refreshGeneration)) return;
            await RefreshDataAsync(showSuccessMessage: false, chooseFavoriteDivision: true);
        }

        private async Task RefreshDataAsync(bool showSuccessMessage, bool chooseFavoriteDivision = false)
        {
            _refreshCts?.Cancel();
            _refreshCts?.Dispose();
            _refreshCts = new CancellationTokenSource();
            var cancellationToken = _refreshCts.Token;
            var generation = Interlocked.Increment(ref _refreshGeneration);
            var requestedSeasonKey = _selectedSeasonKey;
            var requestedSeasonLabel = _selectedSeasonLabel;
            _isRefreshing = true;
            SetLoading(true);
            SetMessage("", false);
            _dataConsistencyWarning = null;
            cachePanel.IsVisible = false;

            try
            {
                ScheduleFetcher.FetchAllResult? fetchResult = null;
                string? cacheReadNotice = null;
                try
                {
                    fetchResult = await ScheduleFetcher.FetchSeasonAsync(string.IsNullOrWhiteSpace(requestedSeasonKey) ? null : requestedSeasonKey, cancellationToken);
                }
                catch
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    fetchResult = null;
                }
                if (generation != Volatile.Read(ref _refreshGeneration)) return;

                IReadOnlyCollection<ScheduleFetcher.Item> div1 = fetchResult == null ? Array.Empty<ScheduleFetcher.Item>() : fetchResult.Div1;
                IReadOnlyCollection<ScheduleFetcher.Item> div2 = fetchResult == null ? Array.Empty<ScheduleFetcher.Item>() : fetchResult.Div2;
                IReadOnlyCollection<ScheduleFetcher.Item> div3 = fetchResult == null ? Array.Empty<ScheduleFetcher.Item>() : fetchResult.Div3;
                IReadOnlyCollection<ScheduleFetcher.Item> replacement = fetchResult == null ? Array.Empty<ScheduleFetcher.Item>() : fetchResult.Replacement;
                IReadOnlyCollection<ScheduleFetcher.Item> other = fetchResult == null ? Array.Empty<ScheduleFetcher.Item>() : fetchResult.Other;
                _isShowingCache = false;

                ScheduleCacheData? previousCache = null;
                if (fetchResult?.HasAnyData == true)
                {
                    var previousLoad = await ScheduleCacheStore.LoadWithStatusAsync(fetchResult.SeasonKey, fetchResult.SeasonLabel);
                    previousCache = previousLoad.Data;
                    cacheReadNotice = GetCacheReadNotice(previousLoad);
                    if (generation != Volatile.Read(ref _refreshGeneration)) return;
                    if (previousCache != null)
                    {
                        div1 = ScheduleFetcher.SelectDivisionWithCache(div1, previousCache.Div1, fetchResult.Div1Error);
                        div2 = ScheduleFetcher.SelectDivisionWithCache(div2, previousCache.Div2, fetchResult.Div2Error);
                        div3 = ScheduleFetcher.SelectDivisionWithCache(div3, previousCache.Div3, fetchResult.Div3Error);
                        replacement = ScheduleFetcher.SelectDivisionWithCache(replacement, previousCache.Replacement, fetchResult.ReplacementError);
                        other = ScheduleFetcher.SelectDivisionWithCache(other, previousCache.Other, fetchResult.OtherError);
                    }
                }

                if (fetchResult != null && fetchResult.Seasons.Count > 0)
                {
                    UpdateSeasonOptions(fetchResult.Seasons, fetchResult.SeasonKey, fetchResult.SeasonLabel);
                }

                if (fetchResult?.HasAnyData == true)
                {
                    var fetchedAt = fetchResult?.FetchedAt ?? DateTimeOffset.Now;
                    _selectedSeasonKey = fetchResult?.SeasonKey ?? _selectedSeasonKey;
                    _selectedSeasonLabel = fetchResult?.SeasonLabel ?? _selectedSeasonLabel;
                    var errors = fetchResult?.GetErrors().ToArray() ?? Array.Empty<string>();
                    var warnings = new System.Collections.Generic.List<string>();
                    if (!string.IsNullOrWhiteSpace(fetchResult?.DataConsistencyWarning)) warnings.Add(fetchResult.DataConsistencyWarning);
                    if (!string.IsNullOrWhiteSpace(cacheReadNotice)) warnings.Add(cacheReadNotice);
                    if (errors.Length > 0)
                    {
                        warnings.Add("一部の日程を取得できませんでした。保存済みデータがある場合は表示しています: " + string.Join(" / ", errors));
                    }
                    try
                    {
                        var cacheTimestamp = fetchedAt;
                        var isPartial = errors.Length > 0;
                        var categoryErrors = fetchResult is null ? null : new System.Collections.Generic.Dictionary<string, string?>(StringComparer.Ordinal)
                        {
                            ["D1"] = fetchResult.Div1Error, ["D2"] = fetchResult.Div2Error, ["D3"] = fetchResult.Div3Error,
                            ["Replacement"] = fetchResult.ReplacementError, ["Other"] = fetchResult.OtherError
                        };
                        var successfulFetch = fetchResult!;
                        await ScheduleCacheStore.SaveAsync(successfulFetch.SeasonKey, successfulFetch.SeasonLabel, div1, div2, div3, replacement, other, cacheTimestamp, isPartial, categoryErrors, cancellationToken);
                        if (generation != Volatile.Read(ref _refreshGeneration)) return;
                    }
                    catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException or Microsoft.Data.Sqlite.SqliteException)
                    {
                        if (generation != Volatile.Read(ref _refreshGeneration)) return;
                        cancellationToken.ThrowIfCancellationRequested();
                        warnings.Add("日程は取得できましたが、端末への保存に失敗しました。");
                    }
                    _dataConsistencyWarning = warnings.Count == 0 ? null : string.Join("\n", warnings);
                    _databaseBuildTimestampText = fetchedAt.ToLocalTime().ToString("yyyy/MM/dd HH:mm");
                    var statusMessage = _dataConsistencyWarning is { Length: > 0 } warning
                        ? $"{FetchedOfficialScheduleMessage}\n{warning}"
                        : FetchedOfficialScheduleMessage;
                    SetMessage(statusMessage, true, autoHide: string.IsNullOrWhiteSpace(_dataConsistencyWarning));
                }
                else
                {
                    EnsureDefaultSeasonSelection();
                    var fallbackSeasonKey = _selectedSeasonKey;
                    var fallbackSeasonLabel = _selectedSeasonLabel;
                    var cacheLoad = await ScheduleCacheStore.LoadWithStatusAsync(fallbackSeasonKey, fallbackSeasonLabel);
                    var cache = cacheLoad.Data;
                    cacheReadNotice = GetCacheReadNotice(cacheLoad);
                    if (generation != Volatile.Read(ref _refreshGeneration)) return;
                    if (fetchResult is not null)
                    {
                        var failedCategories = new System.Collections.Generic.Dictionary<string, string?>(StringComparer.Ordinal)
                        {
                            ["D1"] = fetchResult.Div1Error, ["D2"] = fetchResult.Div2Error, ["D3"] = fetchResult.Div3Error,
                            ["Replacement"] = fetchResult.ReplacementError, ["Other"] = fetchResult.OtherError
                        };
                        await ScheduleCacheStore.SaveAsync(fallbackSeasonKey, fallbackSeasonLabel,
                            (System.Collections.Generic.IReadOnlyCollection<ScheduleFetcher.Item>?)cache?.Div1 ?? Array.Empty<ScheduleFetcher.Item>(),
                            (System.Collections.Generic.IReadOnlyCollection<ScheduleFetcher.Item>?)cache?.Div2 ?? Array.Empty<ScheduleFetcher.Item>(),
                            (System.Collections.Generic.IReadOnlyCollection<ScheduleFetcher.Item>?)cache?.Div3 ?? Array.Empty<ScheduleFetcher.Item>(),
                            (System.Collections.Generic.IReadOnlyCollection<ScheduleFetcher.Item>?)cache?.Replacement ?? Array.Empty<ScheduleFetcher.Item>(),
                            (System.Collections.Generic.IReadOnlyCollection<ScheduleFetcher.Item>?)cache?.Other ?? Array.Empty<ScheduleFetcher.Item>(),
                            DateTimeOffset.UtcNow, isPartial: true, categoryErrors: failedCategories, cancellationToken: cancellationToken);
                        if (generation != Volatile.Read(ref _refreshGeneration)) return;
                        cacheLoad = await ScheduleCacheStore.LoadWithStatusAsync(fallbackSeasonKey, fallbackSeasonLabel);
                        cache = cacheLoad.Data;
                        cacheReadNotice = GetCacheReadNotice(cacheLoad) ?? cacheReadNotice;
                        if (generation != Volatile.Read(ref _refreshGeneration)) return;
                    }
                    var hasItemsInCache = cache is not null && HasScheduleItems(cache.Div1, cache.Div2, cache.Div3, cache.Replacement, cache.Other);
                    var hasKnownEmptyCategory = cache?.SyncStatuses.Values.Any(status => status.LastSuccessAtUtc.HasValue && status.ItemCount == 0 && !status.IsPartial) == true;
                    if (cache == null || (!hasItemsInCache && !hasKnownEmptyCategory))
                    {
                        _vm.SetItems(
                            Array.Empty<ScheduleFetcher.Item>(),
                            Array.Empty<ScheduleFetcher.Item>(),
                            Array.Empty<ScheduleFetcher.Item>(),
                            Array.Empty<ScheduleFetcher.Item>(),
                            Array.Empty<ScheduleFetcher.Item>());
                        ApplyScoreVisibilityPreference();
                        _vm.SetSource(_vm.CurrentCategory);
                        _vm.TeamFilter = null;
                        ExitFavoriteFilterMode();
                        _vm.VenueFilter = null;
                        RefreshPickers(preserveSelection: false);
                        _databaseBuildTimestampText = "-";
                        SetMessage(string.IsNullOrWhiteSpace(cacheReadNotice) ? FetchFailedMessage : $"{FetchFailedMessage}\n{cacheReadNotice}", true, autoHide: false);
                        UpdateEmptyState();
                        UpdateFavoriteUi();
                        UpdateFilterSummaryUi();
                        return;
                    }

                    div1 = cache.Div1;
                    div2 = cache.Div2;
                    div3 = cache.Div3;
                    replacement = cache.Replacement;
                    other = cache.Other;
                    _isShowingCache = true;
                    _selectedSeasonKey = cache.SeasonKey;
                    _selectedSeasonLabel = cache.SeasonLabel;
                    UpdateSeasonTitle();
                    _databaseBuildTimestampText = cache.LastUpdated.ToLocalTime().ToString("yyyy/MM/dd HH:mm");
                    var cacheWarnings = new System.Collections.Generic.List<string>();
                    if (cache.IsPartial) cacheWarnings.Add("前回取得できた一部の日程のみを表示しています。");
                    if (!string.IsNullOrWhiteSpace(cacheReadNotice)) cacheWarnings.Add(cacheReadNotice);
                    _dataConsistencyWarning = cacheWarnings.Count == 0 ? null : string.Join("\n", cacheWarnings);
                    var cacheMessage = cache.IsPartial ? "前回取得した一部の日程を表示中" : "前回取得した試合日程を表示中";
                    SetMessage(_dataConsistencyWarning is null ? cacheMessage : $"{cacheMessage}\n{_dataConsistencyWarning}", true, autoHide: false);
                }

                // Read the selected category and filters after all network and cache awaits so changes
                // made by the user while refresh was running are retained.
                var currentCategory = _vm.CurrentCategory;
                var preserveFavoriteFilter = _isFavoriteFilterActive && !chooseFavoriteDivision;
                var selectedTeam = chooseFavoriteDivision ? null : _vm.TeamFilter;
                var selectedVenue = _vm.VenueFilter;
                var selectedPeriod = _vm.PeriodFilter;
                _vm.SetItems(div1, div2, div3, replacement, other);
                ApplyScoreVisibilityPreference();
                _vm.SetSource(currentCategory);
                if (_vm.GetCurrentDivisionItemCount() == 0)
                {
                    _vm.SetSource(ScheduleViewModel.CategoryDiv1);
                }

                if (chooseFavoriteDivision)
                {
                    var favoriteDivision = FavoriteTeamLogic.FindHighestFavoriteDivision(
                        _vm.ItemsDiv1.ToList(), _vm.ItemsDiv2.ToList(), _vm.ItemsDiv3.ToList(), _favoriteTeams);
                    if (favoriteDivision.HasValue)
                    {
                        _vm.SetSource(DivisionToCategory(favoriteDivision.Value));
                    }
                }

                bool canPreserveVenue = !string.IsNullOrWhiteSpace(selectedVenue) &&
                    _vm.GetVenuesForPicker().Contains(selectedVenue);

                NormalizeManualTeamSelection(selectedTeam);
                _vm.TeamFilter = _teamFilterManuallySelected ? FindCurrentTeamAlias(selectedTeam) : null;
                _vm.VenueFilter = canPreserveVenue ? selectedVenue : null;
                _vm.PeriodFilter = selectedPeriod;
                if (preserveFavoriteFilter)
                {
                    if (_favoriteTeams.Count == 0)
                    {
                        ExitFavoriteFilterMode();
                        SetMessage(NoFavoriteMatchMessage, true, autoHide: true);
                    }
                    else
                    {
                        _vm.FavoriteTeamFilters = _favoriteTeams.ToArray();
                        _vm.ShowFavoritesAcrossDivisions = true;
                    }
                }
                else
                {
                    ExitFavoriteFilterMode();
                }
                _vm.ApplyFilters();
                RefreshCategoryTabs();
                RefreshPickers(preserveSelection: true);
                ScrollScheduleToStart();


                UpdateEmptyState();
                UpdateFavoriteUi();
                UpdateFilterSummaryUi();
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            catch
            {
                if (generation != Volatile.Read(ref _refreshGeneration)) return;
                cancellationToken.ThrowIfCancellationRequested();
                SetMessage(FetchFailedMessage, true, autoHide: false);
                UpdateEmptyState();
                UpdateFavoriteUi();
                UpdateFilterSummaryUi();
            }
            finally
            {
                if (generation == Volatile.Read(ref _refreshGeneration))
                {
                    SetLoading(false);
                    _isRefreshing = false;
                }
            }
        }

        private void OnDiv1Clicked(object? sender, EventArgs e)
        {
            SelectCategory(ScheduleViewModel.CategoryDiv1);
        }

        private void OnDiv2Clicked(object? sender, EventArgs e)
        {
            SelectCategory(ScheduleViewModel.CategoryDiv2);
        }

        private void OnDiv3Clicked(object? sender, EventArgs e)
        {
            SelectCategory(ScheduleViewModel.CategoryDiv3);
        }

        private void OnReplacementClicked(object? sender, EventArgs e)
        {
            SelectCategory(ScheduleViewModel.CategoryReplacement);
        }

        private void OnOtherClicked(object? sender, EventArgs e)
        {
            SelectCategory(ScheduleViewModel.CategoryOther);
        }

        private void SelectCategory(string category)
        {
            var wasFavoriteScope = _isFavoriteFilterActive;
            _vm.ShowAllCategoriesForPeriod = false;
            _vm.SetSource(category);
            if (wasFavoriteScope)
            {
                _vm.ShowFavoritesAcrossDivisions = false;
                _vm.TeamFilter = null;
                _teamFilterManuallySelected = false;
                _vm.FavoriteTeamFilters = _favoriteTeams.ToArray();
                _isFavoriteFilterActive = true;
            }
            else
            {
                NormalizeManualTeamSelection(_vm.TeamFilter);
                _vm.TeamFilter = _teamFilterManuallySelected ? FindCurrentTeamAlias(_vm.TeamFilter) : null;
            }

            _vm.ApplyFilters();
            UpdateTabVisual(_vm.CurrentCategory);
            UpdateScopeVisual();
            RefreshPickers(preserveSelection: true);
            ScrollScheduleToStart();
            UpdateEmptyState();
            UpdateFavoriteUi();
            UpdateFilterSummaryUi();
        }

        private async void OnDivisionTabsSwiped(object? sender, SwipedEventArgs e)
        {
            if (e.Direction is not (SwipeDirection.Left or SwipeDirection.Right))
            {
                return;
            }

            await TurnSchedulePageAsync(e.Direction);
        }

        private Task TurnSchedulePageAsync(SwipeDirection direction)
        {
            var currentDivision = _vm.CurrentDivision;
            if (currentDivision is < 1 or > 3)
            {
                return Task.CompletedTask;
            }

            var swipeDirection = direction switch
            {
                SwipeDirection.Left => DivisionSwipeDirection.Left,
                SwipeDirection.Right => DivisionSwipeDirection.Right,
                _ => (DivisionSwipeDirection?)null
            };
            if (swipeDirection is null)
            {
                return Task.CompletedTask;
            }

            var targetDivision = DivisionSwipeNavigation.GetAdjacentDivision(currentDivision, swipeDirection.Value);
            if (targetDivision is null)
            {
                return Task.CompletedTask;
            }
            SelectCategory(DivisionToCategory(targetDivision.Value));
            return Task.CompletedTask;
        }

#if ANDROID
        private void OnScheduleListHandlerChanged(object? sender, EventArgs e)
        {
            if (_divisionSwipeRecyclerView is not null && _divisionSwipeTouchListener is not null)
            {
                _divisionSwipeRecyclerView.RemoveOnItemTouchListener(_divisionSwipeTouchListener);
            }

            _divisionSwipeRecyclerView = list.Handler?.PlatformView as AndroidX.RecyclerView.Widget.RecyclerView;
            _divisionSwipeTouchListener = null;
            if (_divisionSwipeRecyclerView is null)
            {
                return;
            }

            var view = _divisionSwipeRecyclerView;
            var context = view.Context;
            if (context is null)
            {
                return;
            }

            var density = view.Resources?.DisplayMetrics?.Density ?? 1f;
            var touchSlop = Android.Views.ViewConfiguration.Get(context)?.ScaledTouchSlop ?? 0;
            var minimumDistance = Math.Max(
                touchSlop * 3f,
                48f * density);
            _divisionSwipeTouchListener = new ScheduleSwipeTouchListener(
                minimumDistance,
                direction =>
                {
                    var mauiDirection = direction == DivisionSwipeDirection.Left
                        ? SwipeDirection.Left
                        : SwipeDirection.Right;
                    _ = TurnSchedulePageAsync(mauiDirection);
                });
            view.AddOnItemTouchListener(_divisionSwipeTouchListener);
        }

        private sealed class ScheduleSwipeTouchListener : AndroidX.RecyclerView.Widget.RecyclerView.SimpleOnItemTouchListener
        {
            private const float HorizontalDominanceRatio = 1.2f;
            private readonly float _minimumDistance;
            private readonly Action<DivisionSwipeDirection> _onSwipe;
            private float _startX;
            private float _startY;
            private bool _captured;

            public ScheduleSwipeTouchListener(float minimumDistance, Action<DivisionSwipeDirection> onSwipe)
            {
                _minimumDistance = minimumDistance;
                _onSwipe = onSwipe;
            }

            public override bool OnInterceptTouchEvent(
                AndroidX.RecyclerView.Widget.RecyclerView recyclerView,
                Android.Views.MotionEvent motionEvent)
            {
                switch (motionEvent.ActionMasked)
                {
                    case Android.Views.MotionEventActions.Down:
                        _startX = motionEvent.GetX();
                        _startY = motionEvent.GetY();
                        _captured = false;
                        return false;
                    case Android.Views.MotionEventActions.Move:
                        if (TryGetDirection(motionEvent, out _))
                        {
                            _captured = true;
                            return true;
                        }
                        return false;
                    case Android.Views.MotionEventActions.Up:
                        if (_captured)
                        {
                            return true;
                        }

                        if (TryGetDirection(motionEvent, out var direction))
                        {
                            _onSwipe(direction);
                        }
                        Reset();
                        return false;
                    case Android.Views.MotionEventActions.Cancel:
                        Reset();
                        return false;
                    default:
                        return false;
                }
            }

            public override void OnTouchEvent(
                AndroidX.RecyclerView.Widget.RecyclerView recyclerView,
                Android.Views.MotionEvent motionEvent)
            {
                if (motionEvent.ActionMasked == Android.Views.MotionEventActions.Up)
                {
                    if (_captured && TryGetDirection(motionEvent, out var direction))
                    {
                        _onSwipe(direction);
                    }
                    Reset();
                }
                else if (motionEvent.ActionMasked == Android.Views.MotionEventActions.Cancel)
                {
                    Reset();
                }
            }

            private bool TryGetDirection(Android.Views.MotionEvent motionEvent, out DivisionSwipeDirection direction)
                => DivisionSwipeGesture.TryClassify(
                    _startX,
                    _startY,
                    motionEvent.GetX(),
                    motionEvent.GetY(),
                    _minimumDistance,
                    HorizontalDominanceRatio,
                    out direction);

            private void Reset()
            {
                _startX = 0;
                _startY = 0;
                _captured = false;
            }
        }
#endif

        private void UpdateTabVisual(int active)
        {
            UpdateTabVisual(active switch
            {
                1 => ScheduleViewModel.CategoryDiv1,
                2 => ScheduleViewModel.CategoryDiv2,
                3 => ScheduleViewModel.CategoryDiv3,
                4 => ScheduleViewModel.CategoryReplacement,
                _ => ScheduleViewModel.CategoryOther
            });
        }

        private void UpdateTabVisual(string active)
        {
            var normalized = ScheduleViewModel.NormalizeCategoryCode(active);
            ApplyTabVisual(btnDiv1, normalized == ScheduleViewModel.CategoryDiv1);
            ApplyTabVisual(btnDiv2, normalized == ScheduleViewModel.CategoryDiv2);
            ApplyTabVisual(btnDiv3, normalized == ScheduleViewModel.CategoryDiv3);
            ApplyTabVisual(btnReplacement, normalized == ScheduleViewModel.CategoryReplacement);
            ApplyTabVisual(btnOther, normalized == ScheduleViewModel.CategoryOther);
        }

        private static void ApplyTabVisual(Microsoft.Maui.Controls.Button button, bool active)
        {
            button.BackgroundColor = active ? PageStyles.Blue : Colors.Transparent;
            button.TextColor = active ? Colors.White : PageStyles.Navy;
            PageStyles.ThemeSemanticView(button);
            button.Opacity = active ? 1.0 : 0.85;
        }

        private async void OnSeasonChanged(object? sender, EventArgs e)
        {
            if (_suppressPickerEvents || seasonPicker.SelectedIndex < 0 || seasonPicker.SelectedIndex >= _seasonOptions.Count)
            {
                return;
            }

            var selected = _seasonOptions[seasonPicker.SelectedIndex];
            if (string.Equals(_selectedSeasonKey, selected.SeasonKey, StringComparison.Ordinal))
            {
                return;
            }

            _selectedSeasonKey = selected.SeasonKey;
            _selectedSeasonLabel = selected.SeasonLabel;
            UpdateSeasonTitle();
            _teamFilterManuallySelected = false;
            ExitFavoriteFilterMode();
            await RefreshDataAsync(showSuccessMessage: true, chooseFavoriteDivision: true);
        }

        private void UpdateSeasonOptions(
            System.Collections.Generic.IReadOnlyList<ScheduleFetcher.SeasonOption> seasons,
            string selectedSeasonKey,
            string selectedSeasonLabel)
        {
            _seasonOptions.Clear();
            _seasonOptions.AddRange(seasons);
            _selectedSeasonKey = selectedSeasonKey;
            _selectedSeasonLabel = selectedSeasonLabel;
            UpdateSeasonTitle();

            _suppressPickerEvents = true;
            seasonPicker.ItemsSource = _seasonOptions.Select(season => season.SeasonLabel.Replace("シーズン", "").Trim()).ToArray();
            seasonPicker.SelectedIndex = Math.Max(0, _seasonOptions.FindIndex(season => string.Equals(season.SeasonKey, selectedSeasonKey, StringComparison.Ordinal)));
            _suppressPickerEvents = false;
        }

        private void EnsureDefaultSeasonSelection()
        {
            if (!string.IsNullOrWhiteSpace(_selectedSeasonKey))
            {
                return;
            }

            var firstSeason = _seasonOptions.FirstOrDefault();
            _selectedSeasonKey = firstSeason?.SeasonKey ?? "";
            _selectedSeasonLabel = firstSeason?.SeasonLabel ?? "";
            UpdateSeasonTitle();
            if (_seasonOptions.Count == 0)
            {
                _suppressPickerEvents = true;
                seasonPicker.ItemsSource = Array.Empty<string>();
                seasonPicker.SelectedIndex = -1;
                _suppressPickerEvents = false;
            }
        }

        private void UpdateSeasonTitle()
        {
            var key = string.IsNullOrWhiteSpace(_selectedSeasonKey)
                ? SeasonCatalog.CurrentSeasonKey
                : _selectedSeasonKey;
            var label = SeasonCatalog.ToSeasonUiLabel(key);
            seasonTitleLabel.Text = "日程・結果";
            SemanticProperties.SetDescription(seasonTitleLabel, $"One Rugby Navi2 日程・結果 {label}");
        }

        private void RefreshCategoryTabs()
        {
            btnReplacement.IsVisible = _vm.GetCategoryItemCount(ScheduleViewModel.CategoryReplacement) > 0;
            btnOther.IsVisible = _vm.GetCategoryItemCount(ScheduleViewModel.CategoryOther) > 0;
            var visibleButtons = new[] { btnDiv1, btnDiv2, btnDiv3, btnReplacement, btnOther }
                .Where(button => button.IsVisible)
                .ToArray();
            divisionTabsGrid.ColumnDefinitions.Clear();
            for (var index = 0; index < visibleButtons.Length; index++)
            {
                divisionTabsGrid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
                Grid.SetColumn(visibleButtons[index], index);
            }

            if (!btnReplacement.IsVisible && _vm.CurrentCategory == ScheduleViewModel.CategoryReplacement)
            {
                _vm.SetSource(ScheduleViewModel.CategoryDiv1);
            }

            if (!btnOther.IsVisible && _vm.CurrentCategory == ScheduleViewModel.CategoryOther)
            {
                _vm.SetSource(ScheduleViewModel.CategoryDiv1);
            }

            UpdateTabVisual(_vm.CurrentCategory);
        }

        private void RefreshPickers(bool preserveSelection)
        {
            if (!preserveSelection)
            {
                _vm.TeamFilter = null;
                _vm.VenueFilter = null;
                _vm.PeriodFilter = ScheduleViewModel.DateRangeFilter.All;
                _vm.ApplyFilters();
            }

            var previousTeam = preserveSelection ? _vm.TeamFilter : null;
            var previousVenue = preserveSelection ? _vm.VenueFilter : null;
            var previousPeriod = preserveSelection ? _vm.PeriodFilter : ScheduleViewModel.DateRangeFilter.All;

            var teams = _vm.GetTeamsForPicker();
            var venues = _vm.GetVenuesForPicker();

            _suppressPickerEvents = true;
            teamPicker.ItemsSource = teams;
            venuePicker.ItemsSource = venues;
            teamPicker.SelectedIndex = GetSelectedIndex(teams, previousTeam);
            venuePicker.SelectedIndex = GetSelectedIndex(venues, previousVenue);
            periodPicker.SelectedIndex = (int)previousPeriod;
            _suppressPickerEvents = false;
        }

        private void OnTeamFilterChanged(object? sender, EventArgs e)
        {
            if (_suppressPickerEvents || teamPicker.SelectedIndex < 0)
            {
                return;
            }

            var value = teamPicker.SelectedItem as string;
            var wasAcrossDivisions = _vm.ShowFavoritesAcrossDivisions;
            ExitFavoriteFilterMode();
            if (wasAcrossDivisions && !string.IsNullOrWhiteSpace(value))
            {
                var division = FavoriteTeamLogic.FindDivisionForTeam(value, GetSelectedSeasonStartYear(),
                    _vm.ItemsDiv1.ToList(), _vm.ItemsDiv2.ToList(), _vm.ItemsDiv3.ToList());
                if (division.HasValue)
                {
                    _vm.SetSource(DivisionToCategory(division.Value));
                    UpdateTabVisual(_vm.CurrentCategory);
                    if (!string.IsNullOrWhiteSpace(_vm.VenueFilter) && !_vm.GetVenuesForPicker().Contains(_vm.VenueFilter))
                        _vm.VenueFilter = null;
                }
            }
            _vm.TeamFilter = string.IsNullOrWhiteSpace(value) ? null : value;
            _teamFilterManuallySelected = !string.IsNullOrWhiteSpace(_vm.TeamFilter);
            _vm.ApplyFilters();
            if (wasAcrossDivisions) RefreshPickers(preserveSelection: true);
            ScrollScheduleToStart();
            UpdateEmptyState();
            UpdateFavoriteUi();
            UpdateFilterSummaryUi();
        }

        private void OnVenueFilterChanged(object? sender, EventArgs e)
        {
            if (_suppressPickerEvents || venuePicker.SelectedIndex < 0)
            {
                return;
            }

            var value = venuePicker.SelectedItem as string;
            _vm.VenueFilter = string.IsNullOrWhiteSpace(value) ? null : value;
            _vm.ApplyFilters();
            ScrollScheduleToStart();
            UpdateEmptyState();
            UpdateFavoriteUi();
            UpdateFilterSummaryUi();
        }

        private void OnPeriodFilterChanged(object? sender, EventArgs e)
        {
            if (_suppressPickerEvents || periodPicker.SelectedIndex < 0)
            {
                return;
            }

            _vm.PeriodFilter = (ScheduleViewModel.DateRangeFilter)periodPicker.SelectedIndex;
            _vm.ShowAllCategoriesForPeriod = false;
            _vm.ApplyFilters();
            ScrollScheduleToStart();
            UpdateEmptyState();
            UpdateFilterSummaryUi();
        }

        private void SelectPeriodFilter(ScheduleViewModel.DateRangeFilter filter)
        {
            ExitFavoriteFilterMode();
            _vm.ShowAllCategoriesForPeriod = true;
            _vm.TeamFilter = null;
            _vm.VenueFilter = null;
            _teamFilterManuallySelected = false;
            _vm.PeriodFilter = filter;
            _suppressPickerEvents = true;
            periodPicker.SelectedIndex = (int)filter;
            _suppressPickerEvents = false;
            _vm.ApplyFilters();
            RefreshPickers(preserveSelection: true);
            ScrollScheduleToStart();
            UpdateEmptyState();
            UpdateScopeVisual();
            UpdateFilterSummaryUi();
        }

        private void OnTodayMatchesClicked(object? sender, EventArgs e)
            => SelectPeriodFilter(ScheduleViewModel.DateRangeFilter.Today);

        private void OnResultsClicked(object? sender, EventArgs e)
            => SelectPeriodFilter(ScheduleViewModel.DateRangeFilter.Results);

        private void OnClearFilters(object? sender, EventArgs e)
        {
            ExitFavoriteFilterMode();
            _vm.TeamFilter = null;
            _vm.VenueFilter = null;
            _vm.PeriodFilter = ScheduleViewModel.DateRangeFilter.All;
            _vm.ShowAllCategoriesForPeriod = false;
            _teamFilterManuallySelected = false;
            _vm.ApplyFilters();
            RefreshPickers(preserveSelection: true);
            ScrollScheduleToStart();
            UpdateEmptyState();
            UpdateFavoriteUi();
            UpdateFilterSummaryUi();
        }

        private void OnAllMatchesClicked(object? sender, EventArgs e)
        {
            ExitFavoriteFilterMode();
            _vm.ShowAllCategoriesForPeriod = false;
            _vm.TeamFilter = null;
            _teamFilterManuallySelected = false;
            _vm.ApplyFilters();
            UpdateScopeVisual();
            RefreshPickers(preserveSelection: true);
            ScrollScheduleToStart();
            UpdateEmptyState();
            UpdateFavoriteUi();
            UpdateFilterSummaryUi();
        }

        private void OnFavoriteQuickFilterClicked(object? sender, EventArgs e)
        {
            if (_favoriteTeams.Count == 0)
            {
                SetMessage("お気に入りチームを登録してください。", true, autoHide: true);
                return;
            }

            if (_isFavoriteFilterActive)
            {
                ExitFavoriteFilterMode();
                _vm.ApplyFilters();
            }
            else
            {
                _vm.ShowAllCategoriesForPeriod = false;
                _vm.TeamFilter = null;
                _teamFilterManuallySelected = false;
                _vm.FavoriteTeamFilters = _favoriteTeams.ToArray();
                _vm.ShowFavoritesAcrossDivisions = true;
                _isFavoriteFilterActive = true;
                _vm.ApplyFilters();
            }

            UpdateScopeVisual();
            RefreshPickers(preserveSelection: true);
            ScrollScheduleToStart();
            UpdateEmptyState();
            UpdateFavoriteUi();
            UpdateFilterSummaryUi();
        }

        private void UpdateScopeVisual()
        {
            ApplyTabVisual(scopeAllButton, !_isFavoriteFilterActive);
            ApplyTabVisual(scopeFavoritesButton, _isFavoriteFilterActive);
            scopeFavoritesButton.IsEnabled = _favoriteTeams.Count > 0 || _isFavoriteFilterActive;
        }

        private void OnNextMatchClicked(object? sender, EventArgs e)
        {
            _vm.PeriodFilter = ScheduleViewModel.DateRangeFilter.Upcoming;
            _vm.ApplyFilters();
            RefreshPickers(preserveSelection: true);
            if (_vm.GetNextMatch(ScheduleViewModel.ToJapanWallTime(DateTimeOffset.UtcNow)) is { } next)
            {
                Dispatcher.Dispatch(() =>
                {
                    if (!_vm.FilteredItems.Contains(next)) return;
                    var group = _scheduleDateGroups.FirstOrDefault(candidate => candidate.Contains(next));
                    if (group != null) list.ScrollTo(next, group, ScrollToPosition.MakeVisible, animate: true);
                });
            }
            else
            {
                SetMessage("これからの試合はありません。", true, autoHide: true);
            }
            UpdateEmptyState();
            UpdateFilterSummaryUi();
        }

        private void OnResultVisibilityClicked(object? sender, EventArgs e)
        {
            if (sender is Microsoft.Maui.Controls.Button { BindingContext: MatchItem { HasResult: true } match })
            {
                match.AreScoresHidden = !match.AreScoresHidden;
            }
        }

        private void ApplyScoreVisibilityPreference()
        {
            var hidden = Preferences.Get(AttendancePlanStore.ScoresHiddenPreferenceKey, false);
            foreach (var match in _vm.ItemsDiv1.Concat(_vm.ItemsDiv2).Concat(_vm.ItemsDiv3)
                         .Concat(_vm.ItemsReplacement).Concat(_vm.ItemsOther))
            {
                match.SetScoreVisibilityPreference(hidden);
            }
        }

        private async Task OnInfoMenuAsync()
        {
            var additionalActions = new Dictionary<string, Func<Task>>
            {
                ["更新状況"] = ShowStatusAsync,
                ["キャッシュ削除"] = DeleteCacheAsync
            };
            await PageStyles.ShowNavigationMenuAsync(this, additionalActions);
        }

        private void OnFilteredItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (_groupRefreshQueued) return;
            _groupRefreshQueued = true;
            Dispatcher.Dispatch(() =>
            {
                _groupRefreshQueued = false;
                RefreshScheduleDateGroups();
            });
        }

        private void RefreshScheduleDateGroups()
        {
            _scheduleDateGroups.Clear();
            foreach (var group in _vm.FilteredItems
                         .GroupBy(match => string.IsNullOrWhiteSpace(match.MatchDate) ? "日付未定" : match.MatchDate,
                             StringComparer.Ordinal))
            {
                var firstMatch = group.FirstOrDefault();
                var dateLabel = firstMatch is not null && ScheduleSemantics.TryGetMatchDate(firstMatch.SeasonStartYear, group.Key, out var date)
                    ? date.ToString("yyyy年M月d日 (ddd)", CultureInfo.GetCultureInfo("ja-JP"))
                    : group.Key;
                _scheduleDateGroups.Add(new ScheduleDateGroup(dateLabel, group));
            }
        }

        private void OnToggleFiltersClicked(object? sender, EventArgs e)
        {
            _isFilterExpanded = !_isFilterExpanded;
            UpdateFilterPanelUi();
        }

        private async void OnMatchTapped(object? sender, TappedEventArgs e)
        {
            if (sender is not BindableObject { BindingContext: MatchItem match })
            {
                return;
            }

            try
            {
                await NavigateToMatchAsync(match);
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync("\u78BA\u8A8D", $"\u8A66\u5408\u8A73\u7D30\u3092\u958B\u3051\u307E\u305B\u3093\u3067\u3057\u305F\u3002\n{ex.Message}", "OK");
            }
        }

        private async Task NavigateToMatchAsync(MatchItem match)
        {
            await Navigation.PushAsync(new MatchDetailPage(
                match,
                _vm.ItemsDiv1.ToArray(),
                _vm.ItemsDiv2.ToArray(),
                _vm.ItemsDiv3.ToArray(),
                scheduleCandidates: _vm.ItemsDiv1.Concat(_vm.ItemsDiv2).Concat(_vm.ItemsDiv3)
                    .Concat(_vm.ItemsReplacement).Concat(_vm.ItemsOther).ToArray()));
        }

        private async void OnRefreshClicked(object? sender, EventArgs e)
        {
            await RefreshDataAsync(showSuccessMessage: true);
        }

        public async Task SelectCurrentSeasonAndRefreshAsync()
        {
            var currentKey = SeasonCatalog.CurrentSeasonKey;
            if (string.Equals(_selectedSeasonKey, currentKey, StringComparison.Ordinal))
            {
                if (_hasInitialized) await RefreshDataAsync(showSuccessMessage: true);
                return;
            }

            _selectedSeasonKey = currentKey;
            _selectedSeasonLabel = SeasonCatalog.ToSeasonLabel(currentKey);
            _teamFilterManuallySelected = false;
            _vm.TeamFilter = null;
            _vm.VenueFilter = null;
            ExitFavoriteFilterMode();
            UpdateSeasonTitle();
            _suppressPickerEvents = true;
            seasonPicker.SelectedIndex = _seasonOptions.FindIndex(option => option.SeasonKey == currentKey);
            _suppressPickerEvents = false;
            if (_hasInitialized) await RefreshDataAsync(showSuccessMessage: true, chooseFavoriteDivision: true);
        }

        public async Task SetPeriodFilterFromHomeAsync(ScheduleViewModel.DateRangeFilter filter)
        {
            if (!string.Equals(_selectedSeasonKey, SeasonCatalog.CurrentSeasonKey, StringComparison.Ordinal))
                await SelectCurrentSeasonAndRefreshAsync();
            SelectPeriodFilter(filter);
        }

        private void OnFavoriteClicked(object? sender, EventArgs e)
        {
            var team = _vm.TeamFilter;
            if (string.IsNullOrWhiteSpace(team))
            {
                SetMessage("お気に入りを管理するチームを選択してください。", true, autoHide: true);
                return;
            }

            var seasonYear = GetSelectedSeasonStartYear();
            var teamDivision = FavoriteTeamLogic.FindDivisionForTeam(team, seasonYear, _vm.ItemsDiv1.ToList(), _vm.ItemsDiv2.ToList(), _vm.ItemsDiv3.ToList());
            if (!teamDivision.HasValue)
            {
                SetMessage("このチームのDivisionを確認できません。", true, autoHide: true);
                return;
            }
            var wasFavorite = IsFavoriteTeam(team, seasonYear);
            _favoriteTeams = FavoriteTeamLogic.ToggleInDivision(
                _favoriteTeams,
                team,
                teamDivision.Value,
                seasonYear,
                _vm.ItemsDiv1.ToList(),
                _vm.ItemsDiv2.ToList(),
                _vm.ItemsDiv3.ToList());
            Preferences.Set(FavoriteTeamsKey, FavoriteTeamLogic.Serialize(_favoriteTeams));
            Preferences.Remove(LegacyFavoriteTeamKey);
            ExitFavoriteFilterMode();
            _vm.TeamFilter = null;
            _teamFilterManuallySelected = false;
            _vm.ApplyFilters();
            RefreshPickers(preserveSelection: true);
            ScrollScheduleToStart();
            UpdateEmptyState();
            UpdateFavoriteUi();
            UpdateFilterSummaryUi();
            SetMessage(wasFavorite ? $"お気に入りから解除しました: {team}" : $"お気に入りに登録しました: {team}", true, autoHide: true);
        }
        private async void OnShowStatusClicked(object? sender, EventArgs e)
            => await ShowStatusAsync();

        private async Task ShowStatusAsync()
        {
            var cacheState = _isShowingCache ? "前回取得データを表示中" : "最新取得データを表示中";
            var body =
                $"対象シーズン: {_selectedSeasonLabel}\n" +
                $"表示状態: {cacheState}\n" +
                $"最終更新: {_databaseBuildTimestampText}\n\n" +
                (string.IsNullOrWhiteSpace(_dataConsistencyWarning) ? "" : $"データ確認: {_dataConsistencyWarning}\n\n") +
                $"D1: {_vm.GetCategoryItemCount(ScheduleViewModel.CategoryDiv1)}件 / " +
                $"D2: {_vm.GetCategoryItemCount(ScheduleViewModel.CategoryDiv2)}件 / " +
                $"D3: {_vm.GetCategoryItemCount(ScheduleViewModel.CategoryDiv3)}件 / " +
                $"入替戦: {_vm.GetCategoryItemCount(ScheduleViewModel.CategoryReplacement)}件 / " +
                $"その他: {_vm.GetCategoryItemCount(ScheduleViewModel.CategoryOther)}件\n\n" +
                "取得元: JAPAN RUGBY LEAGUE ONE公式サイト\n" +
                "使用ライブラリとライセンスの詳細は、配布物内のLICENSES.txtを参照してください。";
            await DisplayAlertAsync("更新状況", body, "OK");
        }

        private void SetLoading(bool isLoading)
        {
            loadingPanel.IsVisible = isLoading;
        }

        private void SetMessage(string message, bool visible, bool autoHide = true)
        {
            _messageHideCts?.Cancel();
            _lastMessage = visible ? message : null;
            messageLabel.Text = message;
            messagePanel.IsVisible = visible && !string.IsNullOrWhiteSpace(message);

            if (autoHide && messagePanel.IsVisible)
            {
                _messageHideCts = new CancellationTokenSource();
                _ = HideMessageAfterDelayAsync(_messageHideCts.Token);
            }
        }

        private async Task HideMessageAfterDelayAsync(CancellationToken token)
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(4), token);
                if (!token.IsCancellationRequested)
                {
                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        _lastMessage = null;
                        messageLabel.Text = "";
                        messagePanel.IsVisible = false;
                        UpdateEmptyState();
                    });
                }
            }
            catch (TaskCanceledException)
            {
            }
        }

        private void OnDismissMessageClicked(object? sender, EventArgs e)
        {
            SetMessage("", false);
            UpdateEmptyState();
        }

        private void UpdateFilterPanelUi()
        {
            filterDetailsPanel.IsVisible = _isFilterExpanded;
            filterToggleButton.Text = _isFilterExpanded ? "条件を閉じる" : "絞り込み";
        }

        private void UpdateFilterSummaryUi()
        {
            var parts = new System.Collections.Generic.List<string>();
            if (!string.IsNullOrWhiteSpace(_vm.TeamFilter))
            {
                parts.Add($"\u30C1\u30FC\u30E0: {_vm.TeamFilter}");
            }

            if (!string.IsNullOrWhiteSpace(_vm.VenueFilter))
            {
                parts.Add($"\u4F1A\u5834: {_vm.VenueFilter}");
            }

            if (_vm.PeriodFilter != ScheduleViewModel.DateRangeFilter.All)
            {
                parts.Add($"\u671F\u9593: {GetPeriodFilterText(_vm.PeriodFilter)}");
            }

            if (_vm.ShowAllCategoriesForPeriod)
            {
                parts.Add("カテゴリ: 全カテゴリ");
            }

            filterSummaryLabel.IsVisible = parts.Count > 0;
            filterSummaryLabel.Text = parts.Count == 0
                ? "\u30D5\u30A3\u30EB\u30BF\u306A\u3057"
                : string.Join(" / ", parts);

            var activeFilterCount = (_isFavoriteFilterActive ? 1 : 0)
                + (string.IsNullOrWhiteSpace(_vm.TeamFilter) ? 0 : 1)
                + (string.IsNullOrWhiteSpace(_vm.VenueFilter) ? 0 : 1)
                + (_vm.PeriodFilter == ScheduleViewModel.DateRangeFilter.All ? 0 : 1)
                + (_vm.ShowAllCategoriesForPeriod ? 1 : 0);
            filterCountBadge.IsVisible = activeFilterCount > 0;
            filterCountLabel.Text = activeFilterCount.ToString();
            clearQuickButton.IsVisible = activeFilterCount > 0;
        }

        private static string GetPeriodFilterText(ScheduleViewModel.DateRangeFilter filter)
        {
            return filter switch
            {
                ScheduleViewModel.DateRangeFilter.Upcoming => "\u4ECA\u5F8C\u306E\u8A66\u5408",
                ScheduleViewModel.DateRangeFilter.Past => "\u904E\u53BB\u306E\u8A66\u5408",
                ScheduleViewModel.DateRangeFilter.Today => "\u672C\u65E5",
                ScheduleViewModel.DateRangeFilter.Results => "\u8A66\u5408\u7D50\u679C",
                _ => "\u3059\u3079\u3066"
            };
        }

        private static bool HasScheduleItems(
            System.Collections.Generic.IReadOnlyCollection<ScheduleFetcher.Item> div1,
            System.Collections.Generic.IReadOnlyCollection<ScheduleFetcher.Item> div2,
            System.Collections.Generic.IReadOnlyCollection<ScheduleFetcher.Item> div3,
            System.Collections.Generic.IReadOnlyCollection<ScheduleFetcher.Item> replacement,
            System.Collections.Generic.IReadOnlyCollection<ScheduleFetcher.Item> other)
        {
            return div1.Count > 0 || div2.Count > 0 || div3.Count > 0 || replacement.Count > 0 || other.Count > 0;
        }

        private static string? GetCacheReadNotice(ScheduleCacheLoadResult result)
        {
            if (result.Status == ScheduleCacheLoadStatus.NotFound || result.Status == ScheduleCacheLoadStatus.Available)
                return result.Data?.CacheReadWarning;

            return result.Status switch
            {
                ScheduleCacheLoadStatus.CorruptData => "保存済み日程の一部を読み込めませんでした。表示中のデータは取得できた範囲です。",
                ScheduleCacheLoadStatus.UnsupportedSchema => "保存済み日程の形式が現在のアプリに対応していません。オンラインで再取得してください。",
                ScheduleCacheLoadStatus.StorageError => "端末内の日程データを読み込めませんでした。オンラインで再取得してください。",
                ScheduleCacheLoadStatus.LegacyFallback when !string.IsNullOrWhiteSpace(result.Detail) => "日程データベースを読み込めなかったため、旧キャッシュを表示しています。",
                _ => result.Data?.CacheReadWarning
            };
        }

        private void UpdateEmptyState()
        {
            nextMatchButton.IsEnabled = _vm.FilteredItems.Count > 0;
            if (_vm.FilteredItems.Count > 0)
            {
                emptyStatePanel.IsVisible = false;
                return;
            }

            if (_vm.GetCurrentDivisionItemCount() == 0)
            {
                emptyStateLabel.Text = string.IsNullOrWhiteSpace(_lastMessage)
                    ? "\u8868\u793A\u3067\u304D\u308B\u8A66\u5408\u30C7\u30FC\u30BF\u306F\u3042\u308A\u307E\u305B\u3093"
                    : "\u65E5\u7A0B\u30C7\u30FC\u30BF\u3092\u8868\u793A\u3067\u304D\u307E\u305B\u3093\u3067\u3057\u305F";
                emptyStatePanel.IsVisible = true;
                return;
            }

            if (!string.IsNullOrWhiteSpace(_vm.TeamFilter) ||
                _vm.FavoriteTeamFilters.Count > 0 ||
                !string.IsNullOrWhiteSpace(_vm.VenueFilter) ||
                _vm.PeriodFilter != ScheduleViewModel.DateRangeFilter.All)
            {
                emptyStateLabel.Text = "\u8A72\u5F53\u3059\u308B\u8A66\u5408\u306F\u3042\u308A\u307E\u305B\u3093";
                emptyStatePanel.IsVisible = true;
                return;
            }

            emptyStateLabel.Text = "\u8868\u793A\u3067\u304D\u308B\u8A66\u5408\u30C7\u30FC\u30BF\u306F\u3042\u308A\u307E\u305B\u3093";
            emptyStatePanel.IsVisible = true;
        }

        private void ScrollScheduleToStart()
        {
            if (_scheduleDateGroups.FirstOrDefault(group => group.Count > 0) is { } firstGroup)
            {
                list.ScrollTo(firstGroup[0], firstGroup, ScrollToPosition.Start, animate: false);
            }
        }

        private void LoadFavoriteTeams()
        {
            var hasV2 = Preferences.ContainsKey(FavoriteTeamsKey);
            var loaded = FavoriteTeamLogic.Load(
                hasV2 ? Preferences.Get(FavoriteTeamsKey, "") : null,
                Preferences.Get(LegacyFavoriteTeamKey, ""));
            _favoriteTeams = loaded.Favorites;
            if (loaded.RequiresWriteBack)
            {
                Preferences.Set(FavoriteTeamsKey, FavoriteTeamLogic.Serialize(_favoriteTeams));
                Preferences.Remove(LegacyFavoriteTeamKey);
            }
        }

        private void UpdateFavoriteUi()
        {
            var selectedTeam = _vm.TeamFilter;
            var hasSelection = !string.IsNullOrWhiteSpace(selectedTeam);
            var isSelectedFavorite = hasSelection && IsFavoriteTeam(selectedTeam!, GetSelectedSeasonStartYear());
            var favoriteSummary = FavoriteTeamLogic.FormatFavoriteSummary(
                _favoriteTeams, selectedTeam, isSelectedFavorite);
            favoriteTeamLabel.Text = $"{(_isFavoriteFilterActive ? "★" : "☆")} {favoriteSummary}";
            favoriteTeamLabel.IsEnabled = _favoriteTeams.Count > 0;
            favoriteTeamLabel.Opacity = _favoriteTeams.Count > 0 ? 1 : 0.65;

            favoriteButton.Text = isSelectedFavorite ? "お気に入り解除" : "お気に入り登録";
            favoriteButton.IsEnabled = hasSelection;
        }

        private void ExitFavoriteFilterMode()
        {
            _isFavoriteFilterActive = false;
            _vm.ShowFavoritesAcrossDivisions = false;
            _vm.FavoriteTeamFilters = Array.Empty<string>();
            UpdateScopeVisual();
        }

        private string? FindCurrentTeamAlias(string? name, System.Collections.Generic.IReadOnlyList<string>? teams = null)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            teams ??= _vm.GetTeamsForPicker();
            var seasonYear = GetSelectedSeasonStartYear();
            return teams.FirstOrDefault(team => SeasonCatalog.AreSameTeamName(team, name, seasonYear));
        }

        private int GetSelectedSeasonStartYear()
        {
            var seasonYear = SeasonCatalog.ParseSeasonStartYear(_selectedSeasonKey);
            return seasonYear > 0 ? seasonYear : SeasonCatalog.CurrentSeasonStartYear;
        }

        private bool IsFavoriteTeam(string team, int seasonStartYear)
            => _favoriteTeams.Any(favorite => SeasonCatalog.AreSameTeamName(favorite, team, seasonStartYear));

        private System.Collections.Generic.IReadOnlyList<string> FindMatchingFavoritesForCurrentDivision()
        {
            var matches = _vm.CurrentDivision switch
            {
                1 => _vm.ItemsDiv1.ToList(),
                2 => _vm.ItemsDiv2.ToList(),
                3 => _vm.ItemsDiv3.ToList(),
                _ => new System.Collections.Generic.List<MatchItem>()
            };
            return FavoriteTeamLogic.FindMatchingFavorites(matches, _favoriteTeams);
        }

        private static string DivisionToCategory(int division) => division switch
        {
            1 => ScheduleViewModel.CategoryDiv1,
            2 => ScheduleViewModel.CategoryDiv2,
            3 => ScheduleViewModel.CategoryDiv3,
            _ => ScheduleViewModel.CategoryDiv1
        };

        private void NormalizeManualTeamSelection(string? preferredTeam)
        {
            if (!_teamFilterManuallySelected)
            {
                _vm.TeamFilter = null;
                return;
            }

            var matchingTeam = FindCurrentTeamAlias(preferredTeam);
            if (matchingTeam is null)
            {
                _teamFilterManuallySelected = false;
                _vm.TeamFilter = null;
                return;
            }

            _vm.TeamFilter = matchingTeam;
        }
        private async Task OpenWebAsync(string url)
        {
            if (!ExternalWebLink.TryCreateUri(url, out var uri))
            {
                await DisplayAlertAsync("\u78BA\u8A8D", "\u3053\u306E\u30EA\u30F3\u30AF\u306F\u958B\u3051\u307E\u305B\u3093\u3002\u5B89\u5168\u306A http / https URL \u306E\u307F\u5BFE\u5FDC\u3057\u3066\u3044\u307E\u3059\u3002", "OK");
                return;
            }

            try
            {
                await Microsoft.Maui.ApplicationModel.Browser.Default.OpenAsync(
                    uri,
                    Microsoft.Maui.ApplicationModel.BrowserLaunchMode.SystemPreferred);
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync("\u78BA\u8A8D", $"\u30EA\u30F3\u30AF\u3092\u958B\u3051\u307E\u305B\u3093\u3067\u3057\u305F\u3002\n{ex.Message}", "OK");
            }
        }

        private async Task DeleteCacheAsync()
        {
            try
            {
                if (_isRefreshing)
                {
                    await DisplayAlertAsync("確認", "日程の更新が終わってからキャッシュを削除してください。", "OK");
                    return;
                }
                var confirmed = await DisplayAlertAsync(
                    "\u78BA\u8A8D",
                    "\u4FDD\u5B58\u6E08\u307F\u306E\u30AD\u30E3\u30C3\u30B7\u30E5\u3092\u524A\u9664\u3057\u307E\u3059\u3002\u3088\u308D\u3057\u3044\u3067\u3059\u304B\uFF1F",
                    "\u524A\u9664",
                    "\u30AD\u30E3\u30F3\u30BB\u30EB");
                if (!confirmed)
                {
                    return;
                }

                if (_isRefreshing)
                {
                    await DisplayAlertAsync("確認", "日程の更新が終わってからキャッシュを削除してください。", "OK");
                    return;
                }

                if (!await ScheduleCacheStore.DeleteAsync())
                {
                    await DisplayAlertAsync("\u78BA\u8A8D", "\u30AD\u30E3\u30C3\u30B7\u30E5\u3092\u524A\u9664\u3067\u304D\u307E\u305B\u3093\u3067\u3057\u305F\u3002", "OK");
                    return;
                }

                _isShowingCache = false;
                cachePanel.IsVisible = false;
                await DisplayAlertAsync("\u5B8C\u4E86", "\u30AD\u30E3\u30C3\u30B7\u30E5\u3092\u524A\u9664\u3057\u307E\u3057\u305F\u3002", "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync("\u78BA\u8A8D", $"\u30AD\u30E3\u30C3\u30B7\u30E5\u3092\u524A\u9664\u3067\u304D\u307E\u305B\u3093\u3067\u3057\u305F\u3002\n{ex.Message}", "OK");
            }
        }

        private static int GetSelectedIndex(System.Collections.Generic.IReadOnlyList<string> items, string? selectedValue)
        {
            if (string.IsNullOrWhiteSpace(selectedValue))
            {
                return 0;
            }

            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] == selectedValue)
                {
                    return i;
                }
            }

            return 0;
        }
    }
}
