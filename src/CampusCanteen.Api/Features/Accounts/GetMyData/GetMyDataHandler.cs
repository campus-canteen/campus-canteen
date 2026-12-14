using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Carts;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.Orders;
using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.Features.Accounts.GetMyData;

/// <summary>
/// Download my data (D68): everything stored about the signed-in student, as one JSON file. The account (never its
/// password hash), every order with its lines, prices and the student's rating of each dish, the carts, and the wallet
/// with its whole ledger. It reads through the readers the student's own pages use, every row at once.
/// </summary>
public sealed class GetMyDataHandler(
    IAccountRepository accounts,
    IStudentOrdersReader orders,
    ICartRepository carts,
    IWalletHistoryReader wallets,
    CanteenClock clock) : IQueryHandler<GetMyDataQuery, GetMyDataResponse>
{
    public async Task<Result<GetMyDataResponse>> HandleAsync(GetMyDataQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        // The session check has just read this account; it is gone only if deleted in between (404).
        var account = await accounts.GetByIdAsync(query.StudentId, cancellationToken);
        if (account.IsFailure)
        {
            return account.Error;
        }

        var data = new StudentData(
            account.Value,
            await orders.GetAsync(query.StudentId, null, null, 0, int.MaxValue, cancellationToken),
            await carts.GetForStudentAsync(query.StudentId, cancellationToken),
            await wallets.GetAsync(query.StudentId, 0, int.MaxValue, cancellationToken));
        return GetMyDataResponse.From(data, clock.UtcNow, clock.Today);
    }
}

/// <summary>What the export gathers about one student, before it is written as JSON.</summary>
public sealed record StudentData(Account Account, StudentOrdersPage Orders, IReadOnlyList<Cart> Carts, WalletHistoryPage Wallet);
