using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Common;

using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Infrastructure.Persistence.Repositories;

public sealed class EfAccountSessionRepository(CampusCanteenDbContext context) : IAccountSessionRepository
{
    public async Task<Result<AccountSession>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var session = await context.AccountSessions.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        return session is null ? SessionErrors.NotFound(id) : session;
    }

    public async Task<IReadOnlyList<AccountSession>> GetForAccountAsync(Guid accountId, CancellationToken cancellationToken = default) =>
        await context.AccountSessions.AsNoTracking()
            .Where(s => s.AccountId == accountId)
            .OrderByDescending(s => s.LastSeenAtUtc)
            .ThenByDescending(s => s.Id)
            .ToListAsync(cancellationToken);

    public Task AddAsync(AccountSession session, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(session);

        // The id is new (D21): nothing can clash.
        context.AccountSessions.Add(session);
        return Task.CompletedTask;
    }

    public async Task RemoveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        // Tracked and removed, not ExecuteDelete: the removal belongs to the caller's one save (README §8).
        var session = await context.AccountSessions.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (session is not null)
        {
            context.AccountSessions.Remove(session);
        }
    }

    public async Task RemoveForAccountAsync(Guid accountId, Guid? keep = null, CancellationToken cancellationToken = default)
    {
        var sessions = await context.AccountSessions
            .Where(s => s.AccountId == accountId && s.Id != keep)
            .ToListAsync(cancellationToken);
        context.AccountSessions.RemoveRange(sessions);
    }

    public async Task RemoveExpiredAsync(Guid accountId, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        var seenAfter = nowUtc - AccountSession.IdleLimit;
        var sessions = await context.AccountSessions
            .Where(s => s.AccountId == accountId && s.LastSeenAtUtc <= seenAfter)
            .ToListAsync(cancellationToken);
        context.AccountSessions.RemoveRange(sessions);
    }

    // ExecuteUpdate: one UPDATE at once, nothing tracked, so it never joins the request's unit of work (the interface).
    public Task SeenAsync(Guid id, DateTime nowUtc, CancellationToken cancellationToken = default) =>
        context.AccountSessions
            .Where(s => s.Id == id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(s => s.LastSeenAtUtc, nowUtc), cancellationToken);
}
