using CampusCanteen.Domain.Common;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Infrastructure.Persistence;

/// <summary>
/// Commits a command's changes in one SQLite transaction. Losing a race is an expected failure, returned as
/// <c>Concurrency.Conflict</c> (409, R5); anything else is a bug and is not caught.
/// </summary>
public sealed class EfUnitOfWork(CampusCanteenDbContext context) : IUnitOfWork
{
    private const int SqliteConstraintViolation = 19;

    public void Reset()
    {
        foreach (var entry in context.ChangeTracker.Entries().ToArray())
        {
            entry.State = EntityState.Detached;
        }
    }

    public async Task<Result> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }
        catch (DbUpdateConcurrencyException)
        {
            // A Version changed, or the row was deleted, since this request read it.
            return ConcurrencyErrors.Conflict;
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqliteException { SqliteErrorCode: SqliteConstraintViolation })
        {
            // A unique index (menu date, dish name) or a foreign key refused it: a racing request got there first.
            return ConcurrencyErrors.Conflict;
        }
    }
}
