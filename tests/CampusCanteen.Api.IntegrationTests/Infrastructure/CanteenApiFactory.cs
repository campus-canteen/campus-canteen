using CampusCanteen.Infrastructure;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CampusCanteen.Api.IntegrationTests.Infrastructure;

/// <summary>
/// The real API in memory, on its own in-memory SQLite database. One factory per test (each test class builds it in
/// its constructor), so every test starts from an empty database. The connection stays open for the factory's
/// lifetime: an in-memory SQLite database exists only while a connection to it is open.
/// </summary>
public sealed class CanteenApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly (string Key, string Value)[] _settings;

    /// <param name="settings">App settings that replace <c>appsettings.json</c> values, e.g. <c>("Canteen:OrdersPageSize", "2")</c>.</param>
    public CanteenApiFactory(params (string Key, string Value)[] settings)
    {
        _settings = settings;
        _connection.Open();
    }

    /// <summary>The API's clock: Monday 2 Nov 2026, 09:30 Bucharest, until a test moves it.</summary>
    public TestClock Clock { get; } = TestClock.MondayMorning();

    /// <summary>Runs <paramref name="query"/> on a fresh <see cref="CampusCanteenDbContext"/> to check what the API stored.</summary>
    public async Task<T> InDatabaseAsync<T>(Func<CampusCanteenDbContext, Task<T>> query)
    {
        ArgumentNullException.ThrowIfNull(query);

        using var scope = Services.CreateScope();
        return await query(scope.ServiceProvider.GetRequiredService<CampusCanteenDbContext>());
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.UseEnvironment("Testing");
        foreach (var (key, value) in _settings)
        {
            builder.UseSetting(key, value);
        }

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<CampusCanteenDbContext>>();
            services.AddDbContext<CampusCanteenDbContext>(options => options.UseCanteenSqlite(_connection));

            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            _connection.Dispose();
        }
    }
}
