namespace CampusCanteen.Domain.Wallets;

/// <summary>
/// The read side of the student's <c>GetMyWallet</c> (D66): the balance and one page of the ledger, as plain records. It
/// never loads the aggregate (README §8.1). Never fails: a student with no wallet has a balance of 0 and no entries.
/// </summary>
public interface IWalletHistoryReader
{
    /// <summary>
    /// The student's balance (every entry's sum) and the entries from <paramref name="skip"/>, at most
    /// <paramref name="take"/>, newest first; <see cref="WalletHistoryPage.TotalCount"/> counts them all.
    /// </summary>
    Task<WalletHistoryPage> GetAsync(Guid studentId, int skip, int take, CancellationToken cancellationToken = default);
}

/// <param name="Entries">Newest first.</param>
public sealed record WalletHistoryPage(decimal Balance, IReadOnlyList<WalletHistoryRow> Entries, int TotalCount);

/// <summary>
/// One ledger entry. <paramref name="OrderId"/> and <paramref name="MenuDate"/> name the order a charge or refund belongs
/// to; both are <c>null</c> for a top-up or payout. <paramref name="ByCard"/> is true only for a top-up paid by card (D67),
/// false for one at the counter and for every other entry.
/// </summary>
public sealed record WalletHistoryRow(
    Guid Id,
    WalletEntryKind Kind,
    decimal Amount,
    DateTime CreatedAtUtc,
    Guid? OrderId,
    DateOnly? MenuDate,
    bool ByCard);
