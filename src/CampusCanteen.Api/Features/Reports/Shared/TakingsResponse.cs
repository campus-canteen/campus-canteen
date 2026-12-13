using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.Features.Reports.Shared;

/// <summary>
/// The money of a day, or of a period summed, in RON (D66): <paramref name="TakenWallet"/> what wallet orders not cancelled
/// still hold, <paramref name="TakenCounter"/> the totals of <c>AtCounter</c> orders picked up, <paramref name="Refunded"/>
/// every refund to a wallet, <paramref name="KeptFromNoShows"/> the part of <paramref name="TakenWallet"/> from no-shows.
/// Top-ups and payouts are not takings.
/// </summary>
public sealed record TakingsResponse(decimal TakenWallet, decimal TakenCounter, decimal Refunded, decimal KeptFromNoShows)
{
    public static TakingsResponse From(DayTakings takings)
    {
        ArgumentNullException.ThrowIfNull(takings);
        return new(takings.TakenWallet, takings.TakenCounter, takings.Refunded, takings.KeptFromNoShows);
    }

    public static TakingsResponse Sum(IEnumerable<TakingsResponse> days)
    {
        var all = days.ToArray();
        return new(
            all.Sum(day => day.TakenWallet),
            all.Sum(day => day.TakenCounter),
            all.Sum(day => day.Refunded),
            all.Sum(day => day.KeptFromNoShows));
    }
}
