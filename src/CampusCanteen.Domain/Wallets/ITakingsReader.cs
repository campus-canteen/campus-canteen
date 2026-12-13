namespace CampusCanteen.Domain.Wallets;

/// <summary>
/// The read side of the takings in the day and period reports (D66): the money of each menu day, as plain records. It
/// never loads an aggregate (README §8.1). Top-ups and payouts are not takings: they move a student's own money.
/// </summary>
public interface ITakingsReader
{
    /// <summary>
    /// One row per menu date from <paramref name="from"/> to <paramref name="to"/> (both included) that has any money,
    /// oldest first; a day with none is left out, so the caller reads a missing day as <see cref="DayTakings.None"/>.
    /// </summary>
    Task<IReadOnlyList<DayTakings>> GetAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
}

/// <summary>
/// The money of one menu day's orders, in RON.
/// <list type="bullet">
/// <item><paramref name="TakenWallet"/>: what the wallet orders not cancelled still hold, their charges less their refunds.</item>
/// <item><paramref name="TakenCounter"/>: the totals of the <c>AtCounter</c> orders picked up (cash taken at pickup).</item>
/// <item><paramref name="Refunded"/>: every refund to a wallet, a cancel's and a cheaper change's.</item>
/// <item><paramref name="KeptFromNoShows"/>: the part of <paramref name="TakenWallet"/> from orders not collected.</item>
/// </list>
/// </summary>
public sealed record DayTakings(DateOnly Date, decimal TakenWallet, decimal TakenCounter, decimal Refunded, decimal KeptFromNoShows)
{
    public static DayTakings None(DateOnly date) => new(date, 0m, 0m, 0m, 0m);
}
