using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.Features.Wallets.GetMyWallet;

/// <summary>
/// The student's balance in RON and one page of the ledger, newest first; <paramref name="TotalCount"/> counts every entry.
/// A student with no wallet yet has a balance of 0 and no entries (D66).
/// </summary>
public sealed record GetMyWalletResponse(
    decimal Balance,
    IReadOnlyList<GetMyWalletEntryResponse> Entries,
    int Page,
    int PageSize,
    int TotalCount)
{
    public static GetMyWalletResponse From(WalletHistoryPage history, int page, int pageSize)
    {
        ArgumentNullException.ThrowIfNull(history);
        return new(
            history.Balance,
            history.Entries.Select(GetMyWalletEntryResponse.From).ToArray(),
            page,
            pageSize,
            history.TotalCount);
    }
}

/// <summary>
/// One entry: <paramref name="Kind"/> is <c>TopUp</c>, <c>Charge</c>, <c>Refund</c> or <c>Payout</c>; <paramref name="Amount"/>
/// is signed (money in positive, money out negative); the order and its menu date only for a charge or refund;
/// <paramref name="ByCard"/> tells a top-up paid by card (D67) from one at the counter.
/// </summary>
public sealed record GetMyWalletEntryResponse(
    Guid Id,
    string Kind,
    decimal Amount,
    DateTime CreatedAtUtc,
    Guid? OrderId,
    DateOnly? MenuDate,
    bool ByCard)
{
    public static GetMyWalletEntryResponse From(WalletHistoryRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return new(row.Id, row.Kind.ToString(), row.Amount, row.CreatedAtUtc, row.OrderId, row.MenuDate, row.ByCard);
    }
}
