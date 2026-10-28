using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.MenuItems;
using CampusCanteen.Infrastructure.InMemory;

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
        services.AddSingleton<IMenuItemRepository, InMemoryMenuItemRepository>();
        services.AddSingleton<IDailyMenuRepository, InMemoryDailyMenuRepository>();
        services.AddScoped<IUnitOfWork, InMemoryUnitOfWork>();

        return services;
    }
}
