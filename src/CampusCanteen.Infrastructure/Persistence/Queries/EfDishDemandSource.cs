using CampusCanteen.Forecasting;

using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Infrastructure.Persistence.Queries;

/// <summary>
/// The per-dish forecast's reads (D45): each menu's dishes with the portions counted for them, summed in SQL from
/// <see cref="DemandQueries.CountedLines"/> (the counting of the daily series and <c>GetDailyReport</c>) together with
/// the portions turned away sold out (<see cref="DemandQueries.TurnedAway"/>, R19), and the dishes.
/// Read-only, untracked.
/// </summary>
public sealed class EfDishDemandSource(CampusCanteenDbContext context) : IDishDemandSource
{
    public async Task<IReadOnlyList<MenuDish>> GetMenuDishesAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        var onMenus = await context.DailyMenus.AsNoTracking()
            .Where(menu => menu.Date >= from && menu.Date <= to)
            .SelectMany(menu => menu.Entries, (menu, entry) => new { menu.Date, entry.MenuItemId })
            .ToListAsync(cancellationToken);

        var counted = await DemandQueries.CountedLines(context)
            .Where(line => line.MenuDate >= from && line.MenuDate <= to)
            .GroupBy(line => new { line.MenuDate, line.MenuItemId })
            .Select(dish => new { dish.Key.MenuDate, dish.Key.MenuItemId, Portions = dish.Sum(line => line.Quantity) })
            .ToDictionaryAsync(dish => (dish.MenuDate, dish.MenuItemId), dish => dish.Portions, cancellationToken);

        var turnedAway = await DemandQueries.TurnedAway(context)
            .Where(refusal => refusal.MenuDate >= from && refusal.MenuDate <= to)
            .GroupBy(refusal => new { refusal.MenuDate, refusal.MenuItemId })
            .Select(dish => new { dish.Key.MenuDate, dish.Key.MenuItemId, Portions = dish.Sum(refusal => refusal.Portions) })
            .ToDictionaryAsync(dish => (dish.MenuDate, dish.MenuItemId), dish => dish.Portions, cancellationToken);

        return [.. onMenus
            .Select(dish => new MenuDish(
                dish.Date,
                dish.MenuItemId,
                counted.GetValueOrDefault((dish.Date, dish.MenuItemId)),
                turnedAway.GetValueOrDefault((dish.Date, dish.MenuItemId))))
            .OrderBy(dish => dish.Date)];
    }

    public async Task<IReadOnlyList<DishInfo>> GetDishesAsync(CancellationToken cancellationToken = default) =>
        await context.MenuItems.AsNoTracking()
            .Select(item => new DishInfo(item.Id, item.Name, item.IsActive))
            .ToListAsync(cancellationToken);
}
