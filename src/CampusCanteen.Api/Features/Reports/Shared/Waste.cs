namespace CampusCanteen.Api.Features.Reports.Shared;

/// <summary>
/// What the reports count as waste (Sprint 9 item 2, README §7 routes 17 and 30): the <b>leftover</b> is the portions
/// cooked that no order took (cancelled orders do not count, D6), never below 0; the <b>wasted</b> portions are the
/// leftover and the no-shows', food cooked and not eaten; the <b>waste rate</b> is wasted over cooked, to 4 decimals, 0
/// when nothing was cooked. Orders still to collect are not waste. Only the no-shows have a price (R32), so the
/// leftover is counted in portions only.
/// </summary>
public static class Waste
{
    public static int Leftover(int cooked, int ordered) => Math.Max(0, cooked - ordered);

    public static double Rate(int wasted, int cooked) => cooked == 0 ? 0d : Math.Round((double)wasted / cooked, 4);
}
