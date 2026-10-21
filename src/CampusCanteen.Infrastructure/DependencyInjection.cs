using Microsoft.Extensions.DependencyInjection;

namespace CampusCanteen.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the repository implementations behind the interfaces from <c>CampusCanteen.Domain</c>.
    /// Slices only ever see the interfaces, so swapping the store (Sprint 2: EF Core + SQLite) changes this file only.
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        // Sprint 1: in-memory stores live as long as the app, so they are Singletons.
        // #5 (M1): services.AddSingleton<IMenuItemRepository, InMemoryMenuItemRepository>();
        // #6 (M2): services.AddSingleton<IDailyMenuRepository, InMemoryDailyMenuRepository>();

        return services;
    }
}
