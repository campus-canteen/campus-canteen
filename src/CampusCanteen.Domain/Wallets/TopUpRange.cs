namespace CampusCanteen.Domain.Wallets;

/// <summary>
/// How much one top-up may pay in, by the way it is paid (D66, D67): <see cref="Wallet.TopUp"/> checks only the sign, so
/// each way of paying in checks its own range with this first, before anything is read.
/// </summary>
public sealed record TopUpRange(decimal Min, decimal Max)
{
    /// <summary>Cash at the counter: 1 to 500 RON per top-up (D66).</summary>
    public static TopUpRange Counter { get; } = new(1m, 500m);

    /// <summary>By card on the provider's page: 10 to 500 RON per top-up (D67).</summary>
    public static TopUpRange Card { get; } = new(10m, 500m);

    /// <summary>
    /// Whether <paramref name="amount"/> is in the range, both ends included, in RON with at most 2 decimals: a missing
    /// amount or a third decimal is refused rather than rounded, so the wallet never takes other money than was counted.
    /// </summary>
    public Result Check(decimal? amount)
    {
        if (amount is not { } value || value < Min || value > Max || decimal.Round(value, 2) != value)
        {
            return WalletErrors.InvalidTopUp(Min, Max);
        }

        return Result.Success();
    }
}
