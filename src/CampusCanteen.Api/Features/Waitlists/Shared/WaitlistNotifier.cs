using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.MenuItems;
using CampusCanteen.Domain.Notifications;
using CampusCanteen.Domain.Waitlists;

namespace CampusCanteen.Api.Features.Waitlists.Shared;

/// <summary>
/// D70: tells everyone waiting for a dish that it is back. A handler that can give portions back (<c>CancelOrder</c>,
/// <c>UpdateOrder</c>, <c>UpdateDailyMenu</c>) reads <see cref="SoldOut"/> before it changes the menu, then calls
/// <see cref="NotifyDishesBackAsync"/> after, before its one save: the notifications are added and the entries removed
/// in that same save, so a refused or lost change tells nobody. All three run only before the day's cutoff (R2, R20,
/// R14), so a dish is never announced on a closed day.
/// </summary>
public sealed class WaitlistNotifier(IWaitlistRepository waitlists, INotificationRepository notifications, IMenuItemRepository menuItems)
{
    /// <summary>The menu's dishes with no portion left, read before the change.</summary>
    public static IReadOnlySet<Guid> SoldOut(DailyMenu menu)
    {
        ArgumentNullException.ThrowIfNull(menu);
        return menu.Entries.Where(entry => entry.PortionsLeft == 0).Select(entry => entry.MenuItemId).ToHashSet();
    }

    /// <summary>
    /// Every dish of <paramref name="soldOutBefore"/> that has portions now: each student waiting for it that day gets a
    /// <c>DishBack</c> notification and leaves the list. The first to order gets the portions (R4 unchanged).
    /// </summary>
    public async Task NotifyDishesBackAsync(DailyMenu menu, IReadOnlySet<Guid> soldOutBefore, DateTime nowUtc, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(soldOutBefore);

        List<Guid> back = [.. menu.Entries
            .Where(entry => entry.PortionsLeft > 0 && soldOutBefore.Contains(entry.MenuItemId))
            .Select(entry => entry.MenuItemId)];
        if (back.Count == 0)
        {
            return;
        }

        var waiting = await waitlists.GetWaitingAsync(menu.Date, back, cancellationToken);
        if (waiting.Count == 0)
        {
            return;
        }

        var names = (await menuItems.GetByIdsAsync(back, cancellationToken)).ToDictionary(item => item.Id, item => item.Name);
        List<Notification> told = [.. waiting.Select(entry =>
            Notification.DishBack(entry.StudentId, entry.MenuDate, entry.MenuItemId, names[entry.MenuItemId], nowUtc))];
        await notifications.AddAsync(told, cancellationToken);
        await waitlists.RemoveAsync(waiting, cancellationToken);
    }
}
