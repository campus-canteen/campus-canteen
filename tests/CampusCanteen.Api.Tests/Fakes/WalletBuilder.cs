using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>Wallets for arranging handler tests, built through the real domain methods.</summary>
public static class WalletBuilder
{
    /// <summary>The student's wallet holding <paramref name="balance"/> RON (one top-up; none for zero).</summary>
    public static Wallet Holding(Guid studentId, decimal balance, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(clock);

        var wallet = Wallet.Open(studentId);
        if (balance > 0)
        {
            wallet.TopUp(balance, $"test:{Guid.CreateVersion7()}", Guid.CreateVersion7(), clock.GetUtcNow().UtcDateTime);
        }

        return wallet;
    }
}
