using System.Data.Common;

using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

namespace CampusCanteen.Api.IntegrationTests.Persistence;

/// <summary>
/// Runs a reader on its own <see cref="CampusCanteenDbContext"/>, on the factory's database, and counts the SQL commands
/// it sends: the reader tests pin the round trips, so a refactor of a reader can never add one unseen (step F4).
/// </summary>
internal static class CountedReads
{
    public static async Task<(T Result, int Commands)> ReadAsync<T>(
        this CanteenApiFactoryBase factory,
        Func<CampusCanteenDbContext, Task<T>> read)
    {
        using var scope = factory.Services.CreateScope();
        var appOptions = scope.ServiceProvider.GetRequiredService<DbContextOptions<CampusCanteenDbContext>>();
        var counter = new CommandCounter();
        var options = new DbContextOptionsBuilder<CampusCanteenDbContext>(appOptions).AddInterceptors(counter).Options;
        await using var context = new CampusCanteenDbContext(options);

        var result = await read(context);

        return (result, counter.Commands);
    }

    private sealed class CommandCounter : DbCommandInterceptor
    {
        public int Commands { get; private set; }

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            Commands++;
            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }

        public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<object> result,
            CancellationToken cancellationToken = default)
        {
            Commands++;
            return base.ScalarExecutingAsync(command, eventData, result, cancellationToken);
        }
    }
}
