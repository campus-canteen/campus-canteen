using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.Orders;
using CampusCanteen.Infrastructure.Persistence.Queries;

using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Infrastructure.Persistence.Repositories;

/// <summary>
/// <see cref="IPeriodReportReader"/> as read-only grouped projections in SQLite (<see cref="DemandQueries"/>):
/// cooked portions per day and dish, demand per day/dish and status, sold-out refusals turned away (R19), and the
/// students' ratings per dish on orders of the period's days (R31).
/// No aggregate is tracked or materialised, and there is no loop over the days.
/// </summary>
public sealed class EfPeriodReportReader(CampusCanteenDbContext context) : IPeriodReportReader
{
    public async Task<PeriodReport> GetAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        var dayCooked = await context.DailyMenus
            .AsNoTracking()
            .Where(m => m.Date >= from && m.Date <= to)
            .OrderBy(m => m.Date)
            .Select(m => new
            {
                m.Date,
                Cooked = m.Entries.Sum(entry => entry.PortionsTotal),
            })
            .ToListAsync(cancellationToken);

        if (dayCooked.Count == 0)
        {
            return new PeriodReport([], []);
        }

        var days = await LoadDaysAsync(from, to, dayCooked.Select(d => (d.Date, d.Cooked)).ToList(), cancellationToken);
        var dishes = await LoadDishesAsync(from, to, cancellationToken);

        return new PeriodReport(days, dishes);
    }

    private async Task<List<PeriodReportDay>> LoadDaysAsync(
        DateOnly from,
        DateOnly to,
        List<(DateOnly Date, int Cooked)> dayCooked,
        CancellationToken cancellationToken)
    {
        var dayDemand = await DemandQueries.CountedLines(context)
            .AsNoTracking()
            .Where(line => line.MenuDate >= from && line.MenuDate <= to)
            .GroupBy(line => new { line.MenuDate, line.Status })
            .Select(group => new
            {
                group.Key.MenuDate,
                group.Key.Status,
                Portions = group.Sum(line => line.Quantity),
            })
            .ToListAsync(cancellationToken);

        var dayTurnedAway = await DemandQueries.TurnedAway(context)
            .AsNoTracking()
            .Where(refusal => refusal.MenuDate >= from && refusal.MenuDate <= to)
            .GroupBy(refusal => refusal.MenuDate)
            .Select(group => new { MenuDate = group.Key, Portions = group.Sum(refusal => refusal.Portions) })
            .ToDictionaryAsync(row => row.MenuDate, row => row.Portions, cancellationToken);

        return dayCooked
            .Select(day => new PeriodReportDay(
                day.Date,
                day.Cooked,
                dayDemand.Where(row => row.MenuDate == day.Date).Sum(row => row.Portions),
                dayDemand.Where(row => row.MenuDate == day.Date && row.Status == OrderStatus.PickedUp).Sum(row => row.Portions),
                dayDemand.Where(row => row.MenuDate == day.Date && row.Status == OrderStatus.NoShow).Sum(row => row.Portions),
                dayTurnedAway.GetValueOrDefault(day.Date)))
            .ToList();
    }

    private async Task<List<PeriodReportDish>> LoadDishesAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken)
    {
        var dishCooked = await context.DailyMenus
            .AsNoTracking()
            .Where(m => m.Date >= from && m.Date <= to)
            .SelectMany(m => m.Entries, (m, entry) => new { entry.MenuItemId, entry.PortionsTotal })
            .GroupBy(x => x.MenuItemId)
            .Select(group => new
            {
                MenuItemId = group.Key,
                Name = context.MenuItems.Where(item => item.Id == group.Key).Select(item => item.Name).FirstOrDefault(),
                Category = context.MenuItems.Where(item => item.Id == group.Key).Select(item => item.Category).FirstOrDefault(),
                DaysOnMenu = group.Count(),
                Cooked = group.Sum(x => x.PortionsTotal),
            })
            .ToListAsync(cancellationToken);

        var dishDemand = await DemandQueries.CountedLines(context)
            .AsNoTracking()
            .Where(line => line.MenuDate >= from && line.MenuDate <= to)
            .GroupBy(line => new { line.MenuItemId, line.Status })
            .Select(group => new
            {
                group.Key.MenuItemId,
                group.Key.Status,
                Portions = group.Sum(line => line.Quantity),
            })
            .ToListAsync(cancellationToken);

        var dishTurnedAway = await DemandQueries.TurnedAway(context)
            .AsNoTracking()
            .Where(refusal => refusal.MenuDate >= from && refusal.MenuDate <= to)
            .GroupBy(refusal => refusal.MenuItemId)
            .Select(group => new { MenuItemId = group.Key, Portions = group.Sum(refusal => refusal.Portions) })
            .ToDictionaryAsync(row => row.MenuItemId, row => row.Portions, cancellationToken);

        var dishRatings = await LoadDishRatingsAsync(from, to, cancellationToken);

        return dishCooked
            .Select(dish => new PeriodReportDish(
                dish.MenuItemId,
                dish.Name,
                dish.Category,
                dish.DaysOnMenu,
                dish.Cooked,
                dishDemand.Where(row => row.MenuItemId == dish.MenuItemId).Sum(row => row.Portions),
                dishDemand.Where(row => row.MenuItemId == dish.MenuItemId && row.Status == OrderStatus.PickedUp).Sum(row => row.Portions),
                dishDemand.Where(row => row.MenuItemId == dish.MenuItemId && row.Status == OrderStatus.NoShow).Sum(row => row.Portions),
                dishTurnedAway.GetValueOrDefault(dish.MenuItemId),
                dishRatings.GetValueOrDefault(dish.MenuItemId).ThumbsUp,
                dishRatings.GetValueOrDefault(dish.MenuItemId).Ratings))
            .OrderBy(dish => dish.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>
    /// R31: per dish, the thumbs up and all ratings on picked-up orders whose menu date is in the period; a dish with none is
    /// left out. An order whose pickup was undone (R27) keeps its ratings, which count again only once it is picked up again
    /// (Sprint 7 review, finding 2).
    /// </summary>
    private async Task<Dictionary<Guid, (int ThumbsUp, int Ratings)>> LoadDishRatingsAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken)
    {
        var rows = await context.DishRatings
            .AsNoTracking()
            .Join(context.Orders, rating => rating.OrderId, order => order.Id, (rating, order) => new { rating.MenuItemId, rating.Liked, order.MenuDate, order.Status })
            .Where(row => row.MenuDate >= from && row.MenuDate <= to && row.Status == OrderStatus.PickedUp)
            .GroupBy(row => row.MenuItemId)
            .Select(group => new
            {
                MenuItemId = group.Key,
                ThumbsUp = group.Count(row => row.Liked),
                Ratings = group.Count(),
            })
            .ToListAsync(cancellationToken);

        return rows.ToDictionary(row => row.MenuItemId, row => (row.ThumbsUp, row.Ratings));
    }
}
