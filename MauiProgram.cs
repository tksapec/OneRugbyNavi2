using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Storage;
using OneRugbyNavi2.Infrastructure;

namespace OneRugbyNavi2;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		SQLitePCL.Batteries.Init();

		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});
		builder.Services.AddSingleton(serviceProvider => new LeagueOneDatabase(
            Path.Combine(FileSystem.AppDataDirectory, "OneRugbyNavi2"), FileSystem.OpenAppPackageFileAsync));
		builder.Services.AddSingleton(new ScheduleSqliteRepository(
			Path.Combine(FileSystem.AppDataDirectory, "schedule-user-v1.db")));
		builder.Services.AddSingleton(new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }));
		builder.Services.AddSingleton(serviceProvider => new PlayerCatalogDistributionService(
			serviceProvider.GetRequiredService<HttpClient>(),
			Path.Combine(FileSystem.AppDataDirectory, "player-data-v2")));
		builder.Services.AddSingleton<PlayerCatalogLoader>();
		builder.Services.AddSingleton(serviceProvider => new TeamCatalogFetcher(
			serviceProvider.GetRequiredService<HttpClient>(),
			Path.Combine(FileSystem.AppDataDirectory, "OneRugbyNavi2")));

#if DEBUG
		builder.Logging.AddDebug();
#endif

		var app = builder.Build();
		AppServices.Configure(app.Services);
		ScheduleCacheStore.Configure(app.Services.GetRequiredService<ScheduleSqliteRepository>(), FileSystem.AppDataDirectory);
		return app;
	}
}

