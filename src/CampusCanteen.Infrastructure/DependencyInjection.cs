using System.Data.Common;

using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Audit;
using CampusCanteen.Domain.Carts;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.Favourites;
using CampusCanteen.Domain.MenuItems;
using CampusCanteen.Domain.Notifications;
using CampusCanteen.Domain.Orders;
using CampusCanteen.Domain.Ratings;
using CampusCanteen.Domain.Waitlists;
using CampusCanteen.Domain.Wallets;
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
        services.AddScoped<IStudentSpendingReader, EfStudentSpendingReader>();
        services.AddScoped<IDayOrdersReader, EfDayOrdersReader>();
        services.AddScoped<IDailyReportReader, EfDailyReportReader>();
        services.AddScoped<IPeriodReportReader, EfPeriodReportReader>();
        services.AddScoped<ISoldOutLog, EfSoldOutLog>();
        services.AddScoped<IAccountRepository, EfAccountRepository>();
        services.AddScoped<IStudentAccountsReader, EfStudentAccountsReader>();
        services.AddScoped<IPendingRegistrationRepository, EfPendingRegistrationRepository>();
        services.AddScoped<IPendingPasswordResetRepository, EfPendingPasswordResetRepository>();
        services.AddScoped<ICartRepository, EfCartRepository>();
        services.AddScoped<IDishRatingRepository, EfDishRatingRepository>();
        services.AddScoped<IWalletRepository, EfWalletRepository>();
        services.AddScoped<IWalletHistoryReader, EfWalletHistoryReader>();
        services.AddScoped<ITakingsReader, EfTakingsReader>();
        services.AddScoped<INotificationRepository, EfNotificationRepository>();
        services.AddScoped<INotificationsReader, EfNotificationsReader>();
        services.AddScoped<IWaitlistRepository, EfWaitlistRepository>();
        services.AddScoped<IFavouriteDishRepository, EfFavouriteDishRepository>();
        services.AddScoped<IAccountSessionRepository, EfAccountSessionRepository>();
        services.AddScoped<IAuditLogRepository, EfAuditLogRepository>();
        services.AddScoped<IAuditLogReader, EfAuditLogReader>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();

        // The demand forecast (README §8.4, D37, D45): the daily series and the menus' dishes over the D6 query, and the
        // telemetry log and its reader (the administrator's CSV download).
        services.AddScoped<IDemandSeriesSource, EfDemandSeriesSource>();
        services.AddScoped<IDishDemandSource, EfDishDemandSource>();
        services.AddScoped<IForecastLog, EfForecastLog>();
        services.AddScoped<IForecastLogReader, EfForecastLogReader>();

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

    /// <summary>
    /// Creates the SQLite database, or brings it up to date, by applying the migrations in
    /// <c>Persistence/Migrations</c> it has not had yet (D23). EF Core refuses to migrate when the model has changes no
    /// migration covers, so a model change without its migration fails at startup and in every integration test.
    /// </summary>
    public static void MigrateDatabase(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        scope.ServiceProvider.GetRequiredService<CampusCanteenDbContext>().Database.Migrate();
    }
}
