using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>
/// In-memory <see cref="IPendingPasswordResetRepository"/> that honours the interface's error contract (R25): a missing
/// reset is <c>Account.CodeWrong</c>. A test can make the next add, update or remove fail, to reach the handler branches a
/// real store only hits in a race.
/// </summary>
public sealed class FakePendingPasswordResetRepository(params PendingPasswordReset[] resets) : IPendingPasswordResetRepository
{
    private readonly List<PendingPasswordReset> _resets = [.. resets];

    public IReadOnlyList<PendingPasswordReset> Resets => _resets;

    public Error? NextAddError { get; set; }

    public Error? NextUpdateError { get; set; }

    public Error? NextRemoveError { get; set; }

    public int UpdateCount { get; private set; }

    public Task<Result<PendingPasswordReset>> GetByAccountIdAsync(Guid accountId, CancellationToken cancellationToken = default)
    {
        var reset = _resets.Find(r => r.AccountId == accountId);
        return Task.FromResult(reset is null ? AccountErrors.CodeWrong : Result<PendingPasswordReset>.Success(reset));
    }

    public Task<Result<PendingPasswordReset>> AddAsync(PendingPasswordReset reset, CancellationToken cancellationToken = default)
    {
        if (Take(() => NextAddError, () => NextAddError = null) is { } error)
        {
            return Task.FromResult<Result<PendingPasswordReset>>(error);
        }

        _resets.Add(reset);
        return Task.FromResult<Result<PendingPasswordReset>>(reset);
    }

    public Task<Result<PendingPasswordReset>> UpdateAsync(PendingPasswordReset reset, CancellationToken cancellationToken = default)
    {
        if (Take(() => NextUpdateError, () => NextUpdateError = null) is { } error)
        {
            return Task.FromResult<Result<PendingPasswordReset>>(error);
        }

        UpdateCount++;
        return Task.FromResult(_resets.Contains(reset)
            ? Result<PendingPasswordReset>.Success(reset)
            : AccountErrors.CodeWrong);
    }

    public Task<Result> RemoveAsync(PendingPasswordReset reset, CancellationToken cancellationToken = default)
    {
        if (Take(() => NextRemoveError, () => NextRemoveError = null) is { } error)
        {
            return Task.FromResult<Result>(error);
        }

        return Task.FromResult(_resets.Remove(reset) ? Result.Success() : AccountErrors.CodeWrong);
    }

    private static Error? Take(Func<Error?> read, Action clear)
    {
        var error = read();
        clear();
        return error;
    }
}
