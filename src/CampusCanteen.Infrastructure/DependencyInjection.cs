using Microsoft.Extensions.DependencyInjection;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.MenuItems;
using CampusCanteen.Infrastructure.InMemory;

namespace CampusCanteen.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the repository implementations behind the interfaces from <c>CampusCanteen.Domain</c>.
    /// Slices only ever see the interfaces, so swapping the store (Sprint 2: EF Core + SQLite) changes this file only.
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<IMenuItemRepository, InMemoryMenuItemRepository>();
        services.AddSingleton<IDailyMenuRepository, InMemoryDailyMenuRepository>();

        return services;
    }
}
