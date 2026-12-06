namespace OneRugbyNavi2;

public partial class AppShell : Shell
{
	private bool _normalizingPushedPageTabChange;

	public AppShell()
	{
		InitializeComponent();
		Navigating += OnNavigating;
		Navigated += OnNavigated;
		Routing.RegisterRoute(nameof(RankingPage), typeof(RankingPage));
		Routing.RegisterRoute(nameof(InfoPage), typeof(InfoPage));
		Routing.RegisterRoute(nameof(AttendancePlanPage), typeof(AttendancePlanPage));
	}

	private void OnNavigated(object? sender, ShellNavigatedEventArgs args)
	{
		if (CurrentPage is MatchDetailPage matchDetailPage)
			matchDetailPage.RefreshAttendanceStateFromShell();
	}

	private async void OnNavigating(object? sender, ShellNavigatingEventArgs args)
	{
		if (_normalizingPushedPageTabChange || args.Source is not (
			ShellNavigationSource.ShellItemChanged or
			ShellNavigationSource.ShellSectionChanged or
			ShellNavigationSource.ShellContentChanged))
			return;

		var currentPage = CurrentPage;
		var pageName = currentPage?.GetType().Name ?? string.Empty;
		var targetRoute = args.Target.Location.OriginalString;
		var tabRootRoute = BottomNavigationRoute.GetTabRootForTabSelection(pageName, targetRoute);
		if (tabRootRoute is null || !args.CanCancel) return;
		if (!args.Cancel())
			return;

		_normalizingPushedPageTabChange = true;
		try
		{
			// Let Shell finish the cancelled tab-selection event before starting a new
			// absolute-route navigation. Navigating reentrantly from this event can
			// leave the native selected tab and displayed page out of sync.
			await Task.Yield();
			await GoToAsync(tabRootRoute, animate: false);
		}
		catch (Exception exception)
		{
			System.Diagnostics.Debug.WriteLine($"Bottom tab navigation failed: {exception}");
			try
			{
				await DisplayAlertAsync("画面を切り替えられません", "選択したタブを開けませんでした。もう一度お試しください。", "OK");
			}
			catch (Exception alertException)
			{
				System.Diagnostics.Debug.WriteLine($"Bottom tab navigation error notice failed: {alertException}");
			}
		}
		finally
		{
			_normalizingPushedPageTabChange = false;
		}
	}
}
