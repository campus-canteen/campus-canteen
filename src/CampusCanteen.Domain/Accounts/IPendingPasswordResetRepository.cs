namespace CampusCanteen.Domain.Accounts;

/// <summary>
/// Store of the password resets waiting for their code (R25, D58), one per account. Same contract as every repository
/// (D13): expected failures with exactly these codes, never <c>null</c> or an exception. A missing reset fails with
/// <c>Account.CodeWrong</c> (422), R25's answer to a reset nobody asked for, so the route reveals nothing. Each reset
/// has a <c>Version</c> token, so two requests that read the same one cannot both save a change: the second is a
/// <c>Concurrency.Conflict</c> (409) when the unit of work saves.
/// </summary>
public interface IPendingPasswordResetRepository
{
    /// <summary>The reset waiting for <paramref name="accountId"/>, tracked. Fails with <c>Account.CodeWrong</c> (422).</summary>
    Task<Result<PendingPasswordReset>> GetByAccountIdAsync(Guid accountId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a new one. A racing request that added one for the same account first is a <c>Concurrency.Conflict</c> (409)
    /// when the unit of work saves (the unique account index).
    /// </summary>
    Task<Result<PendingPasswordReset>> AddAsync(PendingPasswordReset reset, CancellationToken cancellationToken = default);

    /// <summary>Marks a changed one to be saved. Fails with <c>Account.CodeWrong</c> (422) when it no longer exists.</summary>
    Task<Result<PendingPasswordReset>> UpdateAsync(PendingPasswordReset reset, CancellationToken cancellationToken = default);

    /// <summary>Removes one (its password set). Fails with <c>Account.CodeWrong</c> (422) when it no longer exists.</summary>
    Task<Result> RemoveAsync(PendingPasswordReset reset, CancellationToken cancellationToken = default);
}
