using CampusCanteen.Domain.Common;

namespace CampusCanteen.Infrastructure.InMemory;

/// <summary>
/// Sprint 1 store: the in-memory repositories apply every change at once, so there is nothing left to commit.
/// Handlers still call it, so the EF Core unit of work can replace it without any handler changing.
/// </summary>
public sealed class InMemoryUnitOfWork : IUnitOfWork
{
    public Task<Result> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(Result.Success());
    }
}
