using System.Data.Common;

using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.MenuItems;
using CampusCanteen.Domain.Orders;
using CampusCanteen.Forecasting;
using CampusCanteen.Infrastructure.Persistence;
using CampusCanteen.Infrastructure.Persistence.Queries;
using CampusCanteen.Infrastructure.Persistence.Repositories;

using Microsoft.Data.Sqlite;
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
            options.UseCanteenSqlite(configuration.GetConnectionString("Canteen")));

        services.AddScoped<IMenuItemRepository, EfMenuItemRepository>();
        services.AddScoped<IDailyMenuRepository, EfDailyMenuRepository>();
        services.AddScoped<IOrderRepository, EfOrderRepository>();
        services.AddScoped<IStudentOrdersReader, EfStudentOrdersReader>();
        services.AddScoped<IDailyReportReader, EfDailyReportReader>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();

        // The demand forecast (README §8.4, D37): the daily series over the D6 query, and the telemetry log.
        services.AddScoped<IDemandSeriesSource, EfDemandSeriesSource>();
        services.AddScoped<IForecastLog, EfForecastLog>();

        return services;
    }

    /// <summary>
    /// The SQLite setup of every <see cref="CampusCanteenDbContext"/>, the API's and the tests', with connection pooling
    /// off. A pooled connection is reset when it goes back to the pool, and under parallel requests that reset failed
    /// on a connection still finishing a statement (<c>SQLite Error 5: unable to delete/modify collation sequence due
    /// to active statements</c>, or <c>database is locked</c>): a 500. Opening a local SQLite file is cheap, so every
    /// connection is opened and closed for real instead (README §9.3, D29).
    /// </summary>
    public static DbContextOptionsBuilder UseCanteenSqlite(this DbContextOptionsBuilder options, string? connectionString)
    {
        ArgumentNullException.ThrowIfNull(options);
        var unpooled = new SqliteConnectionStringBuilder(connectionString) { Pooling = false };
        return options.UseSqlite(unpooled.ToString());
    }

    /// <summary>The same setup on a connection the caller already opened (the integration tests' in-memory database).</summary>
    public static DbContextOptionsBuilder UseCanteenSqlite(this DbContextOptionsBuilder options, DbConnection connection)
    {
        ArgumentNullException.ThrowIfNull(options);
        return options.UseSqlite(connection);
    }

    /// <summary>Creates the SQLite schema if the database does not exist yet (D23: no migrations this sprint).</summary>
    public static void EnsureDatabaseCreated(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        scope.ServiceProvider.GetRequiredService<CampusCanteenDbContext>().Database.EnsureCreated();
    }
}
