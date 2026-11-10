using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CampusCanteen.Api.IntegrationTests.Infrastructure;

/// <summary>
/// What every test host shares: the <c>Testing</c> environment, the app's <c>DbContext</c> moved onto the test's
/// database, the shared <see cref="TestClock"/> as the API's <see cref="TimeProvider"/>, and a way to read what the API
/// stored. A derived factory says only which SQLite database the API uses (<see cref="ConfigureDatabase"/>).
/// </summary>
public abstract class CanteenApiFactoryBase : WebApplicationFactory<Program>
{
    /// <summary>The API's clock: Monday 2 Nov 2026, 09:30 Bucharest, until a test moves it.</summary>
    public TestClock Clock { get; } = TestClock.MondayMorning();

    /// <summary>Runs <paramref name="query"/> on a fresh <see cref="CampusCanteenDbContext"/> to check what the API stored.</summary>
    public async Task<T> InDatabaseAsync<T>(Func<CampusCanteenDbContext, Task<T>> query)
    {
        ArgumentNullException.ThrowIfNull(query);

        using var scope = Services.CreateScope();
        return await query(scope.ServiceProvider.GetRequiredService<CampusCanteenDbContext>());
    }

    /// <summary>Points the app's <see cref="CampusCanteenDbContext"/> at the test's SQLite database (always <c>UseCanteenSqlite</c>, D29).</summary>
    protected abstract void ConfigureDatabase(DbContextOptionsBuilder options);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<CampusCanteenDbContext>>();
            services.AddDbContext<CampusCanteenDbContext>(ConfigureDatabase);

            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
        });
    }
}
