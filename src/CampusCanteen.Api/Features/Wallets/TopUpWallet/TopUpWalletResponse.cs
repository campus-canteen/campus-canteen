using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.Features.Wallets.TopUpWallet;

/// <summary>The top-up as saved: who was credited (so the counter can say it aloud), how much, and the balance after it.</summary>
public sealed record TopUpWalletResponse(
    Guid EntryId,
    Guid StudentId,
    string Email,
    string Name,
    decimal Amount,
    decimal Balance,
    DateTime CreatedAtUtc)
{
    public static TopUpWalletResponse From(Account student, Wallet wallet)
    {
        ArgumentNullException.ThrowIfNull(student);
        ArgumentNullException.ThrowIfNull(wallet);

        var entry = wallet.Entries[^1];
        return new(entry.Id, student.Id, student.Email, student.Name, entry.Amount, wallet.Balance, entry.CreatedAtUtc);
    }
}
