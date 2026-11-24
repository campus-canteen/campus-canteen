using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.Orders;
using CampusCanteen.Infrastructure.Persistence.Queries;

using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Infrastructure.Persistence.Repositories;

/// <summary>
/// <see cref="IDailyReportReader"/> as read-only projections: the day's menu (stock and slots), the demand summed per
/// dish and status, and the portions turned away sold out per dish (R19), in SQLite (<see cref="DemandQueries"/>). No aggregate is tracked or materialised.
/// </summary>
public sealed class EfDailyReportReader(CampusCanteenDbContext context) : IDailyReportReader
{
    public async Task<Result<DailyReport>> GetAsync(DateOnly date, CancellationToken cancellationToken = default)
    {
        var menu = await context.DailyMenus
            .AsNoTracking()
            .Where(m => m.Date == date)
            .Select(m => new
            {
                m.Id,
                Entries = m.Entries.Select(entry => new
                {
                    entry.MenuItemId,
                    Name = context.MenuItems.Where(item => item.Id == entry.MenuItemId).Select(item => item.Name).FirstOrDefault(),
                    entry.PortionsTotal,
                    entry.PortionsLeft,
                }).ToList(),
                Slots = m.Slots
                    .OrderBy(slot => slot.Window.Start)
                    .Select(slot => new DailyReportSlot(slot.Window.Start, slot.Window.End, slot.Capacity, slot.Booked))
                    .ToList(),
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (menu is null)
        {
            return DailyMenuErrors.NotFoundForDate(date);
        }

        var demand = await DemandQueries.CountedLines(context)
            .Where(line => line.MenuDate == date)
            .GroupBy(line => new { line.MenuItemId, line.Status })
            .Select(group => new { group.Key.MenuItemId, group.Key.Status, Portions = group.Sum(line => line.Quantity) })
            .ToListAsync(cancellationToken);

        var turnedAway = await DemandQueries.TurnedAway(context)
            .Where(refusal => refusal.MenuDate == date)
            .GroupBy(refusal => refusal.MenuItemId)
            .Select(group => new { MenuItemId = group.Key, Portions = group.Sum(refusal => refusal.Portions) })
            .ToDictionaryAsync(row => row.MenuItemId, row => row.Portions, cancellationToken);

        int Portions(Guid menuItemId, OrderStatus status) =>
            demand.Where(row => row.MenuItemId == menuItemId && row.Status == status).Sum(row => row.Portions);

        var dishes = menu.Entries
            .Select(entry => new DailyReportDish(
                entry.MenuItemId,
                entry.Name,
                entry.PortionsTotal,
                entry.PortionsLeft,
                Portions(entry.MenuItemId, OrderStatus.Placed),
                Portions(entry.MenuItemId, OrderStatus.PickedUp),
                Portions(entry.MenuItemId, OrderStatus.NoShow),
                turnedAway.GetValueOrDefault(entry.MenuItemId)))
            .OrderBy(dish => dish.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return new DailyReport(menu.Id, date, dishes, menu.Slots);
    }
}
