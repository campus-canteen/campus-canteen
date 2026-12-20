using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.Orders;
using CampusCanteen.Infrastructure.Persistence.Queries;

using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Infrastructure.Persistence.Repositories;

/// <summary>
/// <see cref="IPeriodReportReader"/> as read-only projections in SQLite, one per figure: the dishes served on the
/// period's menus with their cooked portions, the demand per day, dish and status (with the no-shows' value, R32) and the portions turned away sold out
/// (<see cref="ReportQueries"/>, D6, R19), and the students' ratings per dish (R31). The days and the dishes are both
/// built from those rows: four round trips, one for a period without a menu. No aggregate is tracked or materialised,
/// and there is no loop over the days.
/// </summary>
public sealed class EfPeriodReportReader(CampusCanteenDbContext context) : IPeriodReportReader
{
    public async Task<PeriodReport> GetAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        var served = await ServedDishes(from, to).ToListAsync(cancellationToken);
        if (served.Count == 0)
        {
            return new PeriodReport([], []);
        }

        var demand = await ReportQueries.Demand(context, from, to).ToListAsync(cancellationToken);
        var turnedAway = await ReportQueries.TurnedAway(context, from, to).ToListAsync(cancellationToken);
        var ratings = await RatingsPerDish(from, to).ToDictionaryAsync(row => row.MenuItemId, cancellationToken);

        return new PeriodReport(Days(served, demand, turnedAway), Dishes(served, demand, turnedAway, ratings));
    }

    /// <summary>One row per menu of the period and dish on it: the date, the dish's name and category, the portions cooked.</summary>
    private IQueryable<ServedDish> ServedDishes(DateOnly from, DateOnly to) =>
        context.DailyMenus
            .AsNoTracking()
            .Where(m => m.Date >= from && m.Date <= to)
            .SelectMany(m => m.Entries, (m, entry) => new ServedDish
            {
                Date = m.Date,
                MenuItemId = entry.MenuItemId,
                Name = context.MenuItems.Where(item => item.Id == entry.MenuItemId).Select(item => item.Name).FirstOrDefault(),
                Category = context.MenuItems.Where(item => item.Id == entry.MenuItemId).Select(item => item.Category).FirstOrDefault(),
                Cooked = entry.PortionsTotal,
            });

    /// <summary>
    /// R31: per dish, the thumbs up and all ratings on picked-up orders whose menu date is in the period; a dish with none is
    /// left out. An order whose pickup was undone (R27) keeps its ratings, which count again only once it is picked up again
    /// (Sprint 7 review, finding 2).
    /// </summary>
    private IQueryable<RatingCount> RatingsPerDish(DateOnly from, DateOnly to) =>
        context.DishRatings
            .AsNoTracking()
            .Join(context.Orders, rating => rating.OrderId, order => order.Id, (rating, order) => new { rating.MenuItemId, rating.Liked, order.MenuDate, order.Status })
            .Where(row => row.MenuDate >= from && row.MenuDate <= to && row.Status == OrderStatus.PickedUp)
            .GroupBy(row => row.MenuItemId)
            .Select(group => new RatingCount
            {
                MenuItemId = group.Key,
                ThumbsUp = group.Count(row => row.Liked),
                Ratings = group.Count(),
            });

    /// <summary>One row per day with a menu, oldest first.</summary>
    private static List<PeriodReportDay> Days(List<ServedDish> served, List<DemandCount> demand, List<TurnedAwayCount> turnedAway) =>
        served
            .GroupBy(dish => dish.Date)
            .OrderBy(day => day.Key)
            .Select(day => new PeriodReportDay(
                day.Key,
                day.Sum(dish => dish.Cooked),
                demand.Where(row => row.MenuDate == day.Key).Sum(row => row.Portions),
                demand.Where(row => row.MenuDate == day.Key && row.Status == OrderStatus.PickedUp).Sum(row => row.Portions),
                demand.Where(row => row.MenuDate == day.Key && row.Status == OrderStatus.NoShow).Sum(row => row.Portions),
                turnedAway.Where(row => row.MenuDate == day.Key).Sum(row => row.Portions),
                demand.Where(row => row.MenuDate == day.Key && row.Status == OrderStatus.NoShow).Sum(row => row.Value)))
            .ToList();

    /// <summary>One row per dish served in the period, ordered by name.</summary>
    private static List<PeriodReportDish> Dishes(
        List<ServedDish> served,
        List<DemandCount> demand,
        List<TurnedAwayCount> turnedAway,
        Dictionary<Guid, RatingCount> ratings) =>
        served
            .GroupBy(dish => dish.MenuItemId)
            .Select(dish => new PeriodReportDish(
                dish.Key,
                dish.First().Name,
                dish.First().Category,
                dish.Count(),
                dish.Sum(day => day.Cooked),
                demand.Where(row => row.MenuItemId == dish.Key).Sum(row => row.Portions),
                demand.Where(row => row.MenuItemId == dish.Key && row.Status == OrderStatus.PickedUp).Sum(row => row.Portions),
                demand.Where(row => row.MenuItemId == dish.Key && row.Status == OrderStatus.NoShow).Sum(row => row.Portions),
                turnedAway.Where(row => row.MenuItemId == dish.Key).Sum(row => row.Portions),
                ratings.GetValueOrDefault(dish.Key)?.ThumbsUp ?? 0,
                ratings.GetValueOrDefault(dish.Key)?.Ratings ?? 0,
                demand.Where(row => row.MenuItemId == dish.Key && row.Status == OrderStatus.NoShow).Sum(row => row.Value)))
            .OrderBy(dish => dish.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

    private sealed class ServedDish
    {
        public DateOnly Date { get; init; }

        public Guid MenuItemId { get; init; }

        public string? Name { get; init; }

        public string? Category { get; init; }

        public int Cooked { get; init; }
    }

    private sealed class RatingCount
    {
        public Guid MenuItemId { get; init; }

        public int ThumbsUp { get; init; }

        public int Ratings { get; init; }
    }
}
