namespace CampusCanteen.Domain.Wallets;

/// <summary>What moved the money of one ledger entry (D66). Stored as a number: never renumber a value.</summary>
public enum WalletEntryKind
{
    /// <summary>Money paid in: at the counter (W2) or by card (D67). Positive.</summary>
    TopUp = 0,

    /// <summary>An order paid from the wallet, or the extra of a changed one. Negative.</summary>
    Charge = 1,

    /// <summary>A cancelled order's charge, or the part of a changed one that went away. Positive.</summary>
    Refund = 2,

    /// <summary>The whole balance paid out in cash, before the account is deleted (D68). Negative.</summary>
    Payout = 3,
}
