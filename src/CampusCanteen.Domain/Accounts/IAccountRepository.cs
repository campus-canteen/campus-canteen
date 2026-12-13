namespace CampusCanteen.Domain.Accounts;

/// <summary>
/// Store of accounts. Reports expected failures with exactly these codes and never with <c>null</c> or an exception
/// (D13). Emails are stored normalised (<see cref="Account.NormalizeEmail"/>) and looked up the same way (R15).
/// </summary>
public interface IAccountRepository
{
    /// <summary>
    /// Fails with <c>Account.DuplicateId</c> (409) when an account with the same id exists. A racing request that took
    /// the same email first is a <c>Concurrency.Conflict</c> (409) when the unit of work saves (the unique email index).
    /// </summary>
    Task<Result<Account>> AddAsync(Account account, CancellationToken cancellationToken = default);

    /// <summary>Fails with <c>Account.NotFound</c> (404).</summary>
    Task<Result<Account>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Fails with <c>Account.NotFound</c> (404) when no account has <paramref name="email"/>.</summary>
    Task<Result<Account>> GetByEmailAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>Whether an account already has <paramref name="email"/> (R15).</summary>
    Task<bool> ExistsWithEmailAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>The canteen staff accounts (manager and counter staff, R18), active or not, by name then email.</summary>
    Task<IReadOnlyList<Account>> GetStaffAsync(CancellationToken cancellationToken = default);

    /// <summary>Marks a changed account to be saved. Fails with <c>Account.NotFound</c> (404) when it no longer exists.</summary>
    Task<Result<Account>> UpdateAsync(Account account, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks an account to be removed (R37, D68); its cart and password reset go with it when the unit of work saves (their
    /// foreign keys cascade), while orders, ratings and the wallet keep the id of an account that no longer exists.
    /// Fails with <c>Account.NotFound</c> (404) when it no longer exists.
    /// </summary>
    Task<Result> RemoveAsync(Account account, CancellationToken cancellationToken = default);
}
