namespace CampusCanteen.Infrastructure.Persistence.Queries;

/// <summary>
/// The named counts the day and period reports share, summed in SQL from <see cref="DemandQueries"/> over a date range
/// (one day for the day report): the portions ordered per day, dish and status (D6) with what they were ordered at
/// (R32, summed in SQL), and the portions turned away sold out per day and dish (R19). A report reads each once and builds its rows from them in memory, so its round trips do
/// not grow with the figures it shows (step F4).
/// </summary>
internal static class ReportQueries
{
    public static IQueryable<DemandCount> Demand(CampusCanteenDbContext context, DateOnly from, DateOnly to) =>
        DemandQueries.CountedLines(context)
            .Where(line => line.MenuDate >= from && line.MenuDate <= to)
            .GroupBy(line => new { line.MenuDate, line.MenuItemId, line.Status })
            .Select(group => new DemandCount
            {
                MenuDate = group.Key.MenuDate,
                MenuItemId = group.Key.MenuItemId,
                Status = group.Key.Status,
                Portions = group.Sum(line => line.Quantity),
                Value = group.Sum(line => line.UnitPrice * line.Quantity),
            });

    public static IQueryable<TurnedAwayCount> TurnedAway(CampusCanteenDbContext context, DateOnly from, DateOnly to) =>
        DemandQueries.TurnedAway(context)
            .Where(refusal => refusal.MenuDate >= from && refusal.MenuDate <= to)
            .GroupBy(refusal => new { refusal.MenuDate, refusal.MenuItemId })
            .Select(group => new TurnedAwayCount
            {
                MenuDate = group.Key.MenuDate,
                MenuItemId = group.Key.MenuItemId,
                Portions = group.Sum(refusal => refusal.Portions),
            });
}
