using CampusCanteen.Infrastructure;

using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.Sqlite;

namespace CampusCanteen.Api.IntegrationTests.Infrastructure;

/// <summary>
/// The real API in memory, on its own in-memory SQLite database. One factory per test (each test class builds it in
/// its constructor), so every test starts from an empty database. The connection stays open for the factory's
/// lifetime: an in-memory SQLite database exists only while a connection to it is open.
/// </summary>
public sealed class CanteenApiFactory : CanteenApiFactoryBase
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly (string Key, string Value)[] _settings;

    /// <summary>
    /// The setting that lets one order take a whole dish (R29 at 100 %, D61), for a test about stock (R4) or the demand
    /// turned away (R19) that orders more than the default 20 %.
    /// </summary>
    public static readonly (string Key, string Value) WholeDishShare = ("Canteen:MaxShareOfDishPercent", "100");

    /// <summary>
    /// Clears the base's <c>Security:RequireHttps=false</c>, so HTTPS is required as the API decides when deployed: everywhere
    /// but Development (D69). An empty value binds as unset.
    /// </summary>
    public static readonly (string Key, string Value) HttpsAsDeployed = ("Security:RequireHttps", "");

    /// <param name="settings">App settings that replace <c>appsettings.json</c> values, e.g. <c>("Canteen:OrdersPageSize", "2")</c>.</param>
    public CanteenApiFactory(params (string Key, string Value)[] settings)
    {
        _settings = settings;
        _connection.Open();
    }

    protected override void ConfigureDatabase(DbContextOptionsBuilder options) => options.UseCanteenSqlite(_connection);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        base.ConfigureWebHost(builder);
        foreach (var (key, value) in _settings)
        {
            builder.UseSetting(key, value);
        }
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
