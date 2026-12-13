using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>
/// In-memory <see cref="IWalletRepository"/> that honours the interface's error contract (not found, already exists). A
/// test can make the next update fail, and reads <see cref="UpdateCount"/> to see a wallet was marked to be saved.
/// </summary>
public sealed class FakeWalletRepository(params Wallet[] wallets) : IWalletRepository
{
    private readonly List<Wallet> _wallets = [.. wallets];

    public IReadOnlyList<Wallet> Wallets => _wallets;

    public int UpdateCount { get; private set; }

    public Error? NextUpdateError { get; set; }

    public Task<Result<Wallet>> GetByStudentIdAsync(Guid studentId, CancellationToken cancellationToken = default)
    {
        var wallet = _wallets.Find(candidate => candidate.StudentId == studentId);
        return Task.FromResult(wallet is null ? WalletErrors.NotFound(studentId) : Result<Wallet>.Success(wallet));
    }

    public Task<Result<Wallet>> AddAsync(Wallet wallet, CancellationToken cancellationToken = default)
    {
        if (_wallets.Exists(candidate => candidate.StudentId == wallet.StudentId))
        {
            return Task.FromResult<Result<Wallet>>(WalletErrors.AlreadyExists(wallet.StudentId));
        }

        _wallets.Add(wallet);
        return Task.FromResult<Result<Wallet>>(wallet);
    }

    public Task<Result<Wallet>> UpdateAsync(Wallet wallet, CancellationToken cancellationToken = default)
    {
        if (NextUpdateError is { } error)
        {
            NextUpdateError = null;
            return Task.FromResult<Result<Wallet>>(error);
        }

        if (!_wallets.Contains(wallet))
        {
            return Task.FromResult<Result<Wallet>>(WalletErrors.NotFound(wallet.StudentId));
        }

        UpdateCount++;
        return Task.FromResult<Result<Wallet>>(wallet);
    }
}
