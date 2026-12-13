using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.Features.Wallets.PayOutWallet;

/// <summary>
/// The payout as saved: who was paid, <paramref name="Amount"/> the cash handed over (positive, though the ledger entry is
/// negative), and the balance after it, always 0.
/// </summary>
public sealed record PayOutWalletResponse(
    Guid EntryId,
    Guid StudentId,
    string Email,
    string Name,
    decimal Amount,
    decimal Balance,
    DateTime CreatedAtUtc)
{
    public static PayOutWalletResponse From(Account student, Wallet wallet)
    {
        ArgumentNullException.ThrowIfNull(student);
        ArgumentNullException.ThrowIfNull(wallet);

        var entry = wallet.Entries[^1];
        return new(entry.Id, student.Id, student.Email, student.Name, -entry.Amount, wallet.Balance, entry.CreatedAtUtc);
    }
}
