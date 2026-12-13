using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.Wallets;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Features.Wallets.GetMyWallet;

/// <summary>
/// The student's wallet (D66): the balance and one page of its history, newest first. A student with no wallet yet gets a
/// balance of 0 and an empty page, never a 404.
/// </summary>
public sealed class GetMyWalletHandler(IWalletHistoryReader wallets, IOptions<CanteenOptions> options)
    : IQueryHandler<GetMyWalletQuery, GetMyWalletResponse>
{
    private readonly int _pageSize = options.Value.WalletEntriesPageSize;

    public async Task<Result<GetMyWalletResponse>> HandleAsync(GetMyWalletQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query.Page < 1)
        {
            return WalletErrors.InvalidPage;
        }

        var history = await wallets.GetAsync(query.StudentId, (query.Page - 1) * _pageSize, _pageSize, cancellationToken);
        return GetMyWalletResponse.From(history, query.Page, _pageSize);
    }
}
