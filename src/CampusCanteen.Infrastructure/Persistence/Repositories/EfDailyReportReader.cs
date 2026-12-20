using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.Orders;
using CampusCanteen.Infrastructure.Persistence.Queries;

using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Infrastructure.Persistence.Repositories;

/// <summary>
/// <see cref="IDailyReportReader"/> as read-only projections: the day's menu (stock and slots), the demand summed per
/// dish and status, and the portions turned away sold out per dish (R19), in SQLite (<see cref="ReportQueries"/>). No
/// aggregate is tracked or materialised; three round trips, one when no menu is published.
/// </summary>
public sealed class EfDailyReportReader(CampusCanteenDbContext context) : IDailyReportReader
{
    public async Task<Result<DailyReport>> GetAsync(DateOnly date, CancellationToken cancellationToken = default)
    {
        var menu = await MenuOn(date).FirstOrDefaultAsync(cancellationToken);
        if (menu is null)
        {
            return DailyMenuErrors.NotFoundForDate(date);
        }

        var demand = await ReportQueries.Demand(context, date, date).ToListAsync(cancellationToken);
        var turnedAway = await ReportQueries.TurnedAway(context, date, date).ToListAsync(cancellationToken);

        return new DailyReport(menu.Id, date, Dishes(menu.Entries, demand, turnedAway), menu.Slots);
    }

    /// <summary>The menu of the date with its dishes' stock and names, and its slots by start time.</summary>
    private IQueryable<MenuRow> MenuOn(DateOnly date) =>
        context.DailyMenus
            .AsNoTracking()
            .Where(m => m.Date == date)
            .Select(m => new MenuRow
            {
                Id = m.Id,
                Entries = m.Entries.Select(entry => new EntryRow
                {
                    MenuItemId = entry.MenuItemId,
                    Name = context.MenuItems.Where(item => item.Id == entry.MenuItemId).Select(item => item.Name).FirstOrDefault(),
                    PortionsTotal = entry.PortionsTotal,
                    PortionsLeft = entry.PortionsLeft,
                }).ToList(),
                Slots = m.Slots
                    .OrderBy(slot => slot.Window.Start)
                    .Select(slot => new DailyReportSlot(slot.Window.Start, slot.Window.End, slot.Capacity, slot.Booked))
                    .ToList(),
            });

    /// <summary>Each dish of the menu with its portions by order status, turned away, and the no-shows' value, ordered by name.</summary>
    private static List<DailyReportDish> Dishes(List<EntryRow> entries, List<DemandCount> demand, List<TurnedAwayCount> turnedAway)
    {
        int Portions(Guid menuItemId, OrderStatus status) =>
            demand.Where(row => row.MenuItemId == menuItemId && row.Status == status).Sum(row => row.Portions);

        decimal NoShowValue(Guid menuItemId) =>
            demand.Where(row => row.MenuItemId == menuItemId && row.Status == OrderStatus.NoShow).Sum(row => row.Value);

        return entries
            .Select(entry => new DailyReportDish(
                entry.MenuItemId,
                entry.Name,
                entry.PortionsTotal,
                entry.PortionsLeft,
                Portions(entry.MenuItemId, OrderStatus.Placed),
                Portions(entry.MenuItemId, OrderStatus.PickedUp),
                Portions(entry.MenuItemId, OrderStatus.NoShow),
                turnedAway.Where(row => row.MenuItemId == entry.MenuItemId).Sum(row => row.Portions),
                NoShowValue(entry.MenuItemId)))
            .OrderBy(dish => dish.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private sealed class MenuRow
    {
        public Guid Id { get; init; }

        public List<EntryRow> Entries { get; init; } = [];

        public List<DailyReportSlot> Slots { get; init; } = [];
    }

    private sealed class EntryRow
    {
        public Guid MenuItemId { get; init; }

        public string? Name { get; init; }

        public int PortionsTotal { get; init; }

        public int PortionsLeft { get; init; }
    }
}
