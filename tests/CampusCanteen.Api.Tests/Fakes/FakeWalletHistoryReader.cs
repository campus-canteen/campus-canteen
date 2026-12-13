using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>
/// <see cref="IWalletHistoryReader"/> that returns the page a test gives it (a balance of 0 and no entries by default), and
/// records what it was asked for in <see cref="LastRequest"/>.
/// </summary>
public sealed class FakeWalletHistoryReader(WalletHistoryPage? page = null) : IWalletHistoryReader
{
    public (Guid StudentId, int Skip, int Take)? LastRequest { get; private set; }

    public Task<WalletHistoryPage> GetAsync(Guid studentId, int skip, int take, CancellationToken cancellationToken = default)
    {
        LastRequest = (studentId, skip, take);
        return Task.FromResult(page ?? new WalletHistoryPage(0m, [], 0));
    }
}
