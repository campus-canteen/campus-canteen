using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>
/// In-memory <see cref="IAccountRepository"/> that honours the interface's error contract. A test can make the next add
/// fail, to reach the handler branches a real store only hits in a race.
/// </summary>
public sealed class FakeAccountRepository(params Account[] accounts) : IAccountRepository
{
    private readonly List<Account> _accounts = [.. accounts];

    public IReadOnlyList<Account> Accounts => _accounts;

    public Error? NextAddError { get; set; }

    /// <summary>Fails the next update, as a store whose account was deleted after it was read.</summary>
    public Error? NextUpdateError { get; set; }

    public Task<Result<Account>> AddAsync(Account account, CancellationToken cancellationToken = default)
    {
        if (NextAddError is { } error)
        {
            NextAddError = null;
            return Task.FromResult<Result<Account>>(error);
        }

        if (_accounts.Exists(existing => existing.Id == account.Id))
        {
            return Task.FromResult<Result<Account>>(AccountErrors.DuplicateId(account.Id));
        }

        _accounts.Add(account);
        return Task.FromResult<Result<Account>>(account);
    }

    public Task<Result<Account>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var account = _accounts.Find(existing => existing.Id == id);
        return Task.FromResult(account is null ? AccountErrors.NotFound(id) : Result<Account>.Success(account));
    }

    public Task<Result<Account>> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalized = Account.NormalizeEmail(email);
        var account = _accounts.Find(existing => existing.Email == normalized);
        return Task.FromResult(account is null ? AccountErrors.EmailNotFound : Result<Account>.Success(account));
    }

    public Task<bool> ExistsWithEmailAsync(string email, CancellationToken cancellationToken = default) =>
        Task.FromResult(_accounts.Exists(existing => existing.Email == Account.NormalizeEmail(email)));

    public Task<IReadOnlyList<Account>> GetStaffAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Account>>(
            [.. _accounts.Where(account => Account.IsStaffRole(account.Role)).OrderBy(a => a.Name).ThenBy(a => a.Email)]);

    public Task<Result<Account>> UpdateAsync(Account account, CancellationToken cancellationToken = default)
    {
        if (NextUpdateError is { } error)
        {
            NextUpdateError = null;
            return Task.FromResult<Result<Account>>(error);
        }

        return Task.FromResult(_accounts.Contains(account) ? Result<Account>.Success(account) : AccountErrors.NotFound(account.Id));
    }

    public Task<Result> RemoveAsync(Account account, CancellationToken cancellationToken = default) =>
        Task.FromResult(_accounts.Remove(account) ? Result.Success() : (Result)AccountErrors.NotFound(account.Id));
}
