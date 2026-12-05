namespace OneRugbyNavi2;

public partial class AppShell : Shell
{
	private bool _normalizingPushedPageTabChange;

	public AppShell()
	{
		InitializeComponent();
		Navigating += OnNavigating;
		Routing.RegisterRoute(nameof(RankingPage), typeof(RankingPage));
		Routing.RegisterRoute(nameof(InfoPage), typeof(InfoPage));
		Routing.RegisterRoute(nameof(AttendancePlanPage), typeof(AttendancePlanPage));
	}

	private async void OnNavigating(object? sender, ShellNavigatingEventArgs args)
	{
		if (_normalizingPushedPageTabChange || args.Source is not (
			ShellNavigationSource.ShellItemChanged or
			ShellNavigationSource.ShellSectionChanged or
			ShellNavigationSource.ShellContentChanged))
			return;

		var pageName = CurrentPage?.GetType().Name ?? string.Empty;
		var targetRoute = args.Target.Location.OriginalString;
		var tabRootRoute = BottomNavigationRoute.GetTabRootAfterPushedPage(pageName, targetRoute);
		if (tabRootRoute is null || !args.CanCancel || !args.Cancel()) return;

		_normalizingPushedPageTabChange = true;
		try
		{
			await GoToAsync(tabRootRoute, animate: false);
		}
		finally
		{
			_normalizingPushedPageTabChange = false;
		}
	}
}

