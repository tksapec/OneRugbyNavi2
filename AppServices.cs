using Microsoft.Extensions.DependencyInjection;

namespace OneRugbyNavi2;

public static class AppServices
{
    private static IServiceProvider? _services;

    public static LeagueOneDatabase Database => GetRequiredService<LeagueOneDatabase>();

    public static void Configure(IServiceProvider services)
        => Interlocked.CompareExchange(ref _services, services ?? throw new ArgumentNullException(nameof(services)), null);

    public static T GetRequiredService<T>() where T : notnull
        => (_services ?? throw new InvalidOperationException("Application services have not been configured."))
            .GetRequiredService<T>();

}
