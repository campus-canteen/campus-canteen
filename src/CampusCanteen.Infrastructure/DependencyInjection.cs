using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.MenuItems;
using CampusCanteen.Domain.Orders;
using CampusCanteen.Infrastructure.Persistence;
using CampusCanteen.Infrastructure.Persistence.Repositories;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CampusCanteen.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the repository and unit-of-work implementations behind the interfaces from <c>CampusCanteen.Domain</c>.
    /// Slices only ever see the interfaces, so swapping the store changes this file only.
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        // Since Sprint 2: EF Core + SQLite, one DbContext per request (Scoped), shared by repositories and unit of work.
        services.AddDbContext<CampusCanteenDbContext>(options =>
            options.UseSqlite(configuration.GetConnectionString("Canteen")));

        services.AddScoped<IMenuItemRepository, EfMenuItemRepository>();
        services.AddScoped<IDailyMenuRepository, EfDailyMenuRepository>();
        services.AddScoped<IOrderRepository, EfOrderRepository>();
        services.AddScoped<IStudentOrdersReader, EfStudentOrdersReader>();
        services.AddScoped<IDailyReportReader, EfDailyReportReader>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();

        return services;
    }

    /// <summary>Creates the SQLite schema if the database does not exist yet (D23: no migrations this sprint).</summary>
    public static void EnsureDatabaseCreated(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        scope.ServiceProvider.GetRequiredService<CampusCanteenDbContext>().Database.EnsureCreated();
    }
}
