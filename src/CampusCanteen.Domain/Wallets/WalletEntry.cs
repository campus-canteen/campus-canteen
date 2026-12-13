namespace CampusCanteen.Domain.Wallets;

/// <summary>
/// One line of a wallet's ledger (D66). Entries are only ever added, never changed or removed. <see cref="Amount"/> is
/// signed: money in is positive, money out negative, so the balance is the plain sum. Created only through
/// <see cref="Wallet"/>.
/// </summary>
public sealed class WalletEntry
{
    private WalletEntry(Guid id, WalletEntryKind kind, decimal amount, string reference, DateTime createdAtUtc)
    {
        Id = id;
        Kind = kind;
        Amount = amount;
        Reference = reference;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; }

    public WalletEntryKind Kind { get; }

    /// <summary>In RON, 2 decimals; positive for a top-up or refund, negative for a charge or payout.</summary>
    public decimal Amount { get; }

    /// <summary>
    /// Unique across every wallet: the same charge, refund or top-up is never written twice. An order's entries are
    /// <c>order:{id}:{n}</c>, so two requests that both move one order's money write the same reference and the second
    /// save fails.
    /// </summary>
    public string Reference { get; }

    public DateTime CreatedAtUtc { get; }

    /// <summary>The order a charge or refund belongs to; <c>null</c> for a top-up or payout.</summary>
    public Guid? OrderId { get; private init; }

    /// <summary>The staff account that took the cash of a top-up or paid out the balance; <c>null</c> otherwise, a top-up by card included (D67).</summary>
    public Guid? ByAccountId { get; private init; }

    internal static WalletEntry ForOrder(WalletEntryKind kind, decimal amount, Guid orderId, int sequence, DateTime createdAtUtc) =>
        new(Guid.CreateVersion7(), kind, amount, $"order:{orderId}:{sequence}", createdAtUtc) { OrderId = orderId };

    internal static WalletEntry ByStaff(WalletEntryKind kind, decimal amount, string reference, Guid byAccountId, DateTime createdAtUtc) =>
        new(Guid.CreateVersion7(), kind, amount, reference, createdAtUtc) { ByAccountId = byAccountId };

    internal static WalletEntry ByCard(decimal amount, string reference, DateTime createdAtUtc) =>
        new(Guid.CreateVersion7(), WalletEntryKind.TopUp, amount, reference, createdAtUtc);
}
