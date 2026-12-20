using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Common;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>
/// In-memory <see cref="IAccountSessionRepository"/> (R44). Adds and removals take effect at once; <see cref="Seen"/>
/// records each last-seen write instead of changing the session, which the domain never changes.
/// </summary>
public sealed class FakeAccountSessionRepository(params AccountSession[] sessions) : IAccountSessionRepository
{
    private readonly List<AccountSession> _sessions = [.. sessions];

    public IReadOnlyList<AccountSession> Sessions => _sessions;

    public List<(Guid Id, DateTime AtUtc)> Seen { get; } = [];

    public Task<Result<AccountSession>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var session = _sessions.Find(s => s.Id == id);
        return Task.FromResult(session is null ? Result<AccountSession>.Failure(SessionErrors.NotFound(id)) : session);
    }

    public Task<IReadOnlyList<AccountSession>> GetForAccountAsync(Guid accountId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<AccountSession>>(
            [.. _sessions.Where(s => s.AccountId == accountId).OrderByDescending(s => s.LastSeenAtUtc).ThenByDescending(s => s.Id)]);

    public Task AddAsync(AccountSession session, CancellationToken cancellationToken = default)
    {
        _sessions.Add(session);
        return Task.CompletedTask;
    }

    public Task RemoveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _sessions.RemoveAll(s => s.Id == id);
        return Task.CompletedTask;
    }

    public Task RemoveForAccountAsync(Guid accountId, Guid? keep = null, CancellationToken cancellationToken = default)
    {
        _sessions.RemoveAll(s => s.AccountId == accountId && s.Id != keep);
        return Task.CompletedTask;
    }

    public Task RemoveExpiredAsync(Guid accountId, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        _sessions.RemoveAll(s => s.AccountId == accountId && s.IsExpired(nowUtc));
        return Task.CompletedTask;
    }

    public Task SeenAsync(Guid id, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        Seen.Add((id, nowUtc));
        return Task.CompletedTask;
    }
}
