namespace CampusCanteen.Domain.Accounts;

/// <summary>
/// Store of the accounts' sessions (R44, D78). Same contract as every repository (D13): it never saves, except
/// <see cref="SeenAsync"/>. Deleting the account deletes its sessions (the database's cascade).
/// </summary>
public interface IAccountSessionRepository
{
    /// <summary>The session, untracked; <c>Session.NotFound</c> when there is none.</summary>
    Task<Result<AccountSession>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>The account's sessions, untracked, the last seen first; none is an empty list. Expired ones included.</summary>
    Task<IReadOnlyList<AccountSession>> GetForAccountAsync(Guid accountId, CancellationToken cancellationToken = default);

    Task AddAsync(AccountSession session, CancellationToken cancellationToken = default);

    /// <summary>Marks the session to be removed, if there is one; never fails.</summary>
    Task RemoveAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks the account's sessions to be removed, all of them or all but <paramref name="keep"/>; never fails.
    /// </summary>
    Task RemoveForAccountAsync(Guid accountId, Guid? keep = null, CancellationToken cancellationToken = default);

    /// <summary>Marks the account's sessions that have expired at <paramref name="nowUtc"/> to be removed; never fails.</summary>
    Task RemoveExpiredAsync(Guid accountId, DateTime nowUtc, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes the session's last-seen instant at once, outside the unit of work: the one write a request that changes
    /// nothing else makes (the session check, at most once per <see cref="AccountSession.SeenInterval"/>), so it never
    /// joins or fails another save. A session gone meanwhile is no error.
    /// </summary>
    Task SeenAsync(Guid id, DateTime nowUtc, CancellationToken cancellationToken = default);
}
