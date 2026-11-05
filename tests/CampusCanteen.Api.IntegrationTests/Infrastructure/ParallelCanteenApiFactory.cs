using CampusCanteen.Infrastructure;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace CampusCanteen.Api.IntegrationTests.Infrastructure;

/// <summary>
/// The real API for **parallel** requests (README §9.3, step 2). <see cref="CanteenApiFactory"/> shares one SQLite
/// connection, which cannot serve two requests at once; here every <c>DbContext</c> opens its own connection to one
/// database, as the running API does with <c>canteen.db</c>.
/// </summary>
public sealed class ParallelCanteenApiFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString;
    private readonly string? _file;
    private readonly SqliteConnection _keeper;

    private ParallelCanteenApiFactory(string connectionString, string? file)
    {
        _connectionString = connectionString;
        _file = file;

        // Keeps a shared in-memory database alive for the factory's lifetime (harmless for a file).
        _keeper = new SqliteConnection(connectionString);
        _keeper.Open();
    }

    /// <summary>The API's clock: Monday 2 Nov 2026, 09:30 Bucharest.</summary>
    public TestClock Clock { get; } = TestClock.MondayMorning();

    /// <summary>A named shared-cache in-memory database, kept alive by one open keeper connection.</summary>
    public static ParallelCanteenApiFactory OnSharedCacheMemory() =>
        new($"Data Source=load-{Guid.NewGuid():N};Mode=Memory;Cache=Shared", null);

    /// <summary>
    /// A temporary database file in SQLite's default journal mode, as the API runs <c>canteen.db</c>; deleted on dispose.
    /// Not WAL: under parallel load, WAL made a closing pooled connection fail with <c>database is locked</c> (D29).
    /// </summary>
    public static ParallelCanteenApiFactory OnTemporaryFile()
    {
        var file = Path.Combine(Path.GetTempPath(), $"campus-canteen-load-{Guid.NewGuid():N}.db");
        return new($"Data Source={file}", file);
    }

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

        // Hundreds of requests per test: log only what went wrong, not every SQL command.
        builder.ConfigureLogging(logging => logging.SetMinimumLevel(LogLevel.Warning));
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<CampusCanteenDbContext>>();
            services.AddDbContext<CampusCanteenDbContext>(options => options.UseCanteenSqlite(_connectionString));

            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            _keeper.Dispose();
            SqliteConnection.ClearAllPools();
            if (_file is not null)
            {
                File.Delete(_file);
            }
        }
    }
}
