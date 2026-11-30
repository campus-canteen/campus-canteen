using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Features.Orders.Shared;

/// <summary>The dish check of <c>PlaceOrder</c> and <c>UpdateOrder</c>: every dish ordered exists and is active.</summary>
public static class OrderedDishes
{
    /// <summary>
    /// The first dish of <paramref name="menuItemIds"/> that is unknown or inactive decides the answer; whether a dish is
    /// on the day's menu is the menu's own check.
    /// </summary>
    public static Result Check(IEnumerable<Guid> menuItemIds, IReadOnlyList<MenuItem> items)
    {
        ArgumentNullException.ThrowIfNull(menuItemIds);
        ArgumentNullException.ThrowIfNull(items);

        foreach (var menuItemId in menuItemIds)
        {
            var item = items.FirstOrDefault(candidate => candidate.Id == menuItemId);
            if (item is null)
            {
                return DailyMenuErrors.UnknownMenuItem(menuItemId);
            }

            if (!item.IsActive)
            {
                return MenuItemErrors.Inactive(item.Id);
            }
        }

        return Result.Success();
    }
}
