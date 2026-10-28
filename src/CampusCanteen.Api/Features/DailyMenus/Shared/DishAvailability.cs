using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Features.DailyMenus.Shared;

/// <summary>
/// R9, the part that needs the MenuItems aggregate: every dish put on a menu exists and is active. Shared by the
/// Publish and Update handlers. An empty id is left to the domain, which reports <c>DailyMenu.MenuItemRequired</c>.
/// </summary>
public static class DishAvailability
{
    public static async Task<Result> CheckAsync(
        IMenuItemRepository menuItems,
        IEnumerable<NewMenuEntry> entries,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(menuItems);
        ArgumentNullException.ThrowIfNull(entries);

        var ids = entries.Select(e => e.MenuItemId).Where(id => id != Guid.Empty).Distinct().ToList();
        var found = await menuItems.GetByIdsAsync(ids, cancellationToken);

        var missing = ids.Find(id => !found.Any(item => item.Id == id));
        if (missing != Guid.Empty)
        {
            return DailyMenuErrors.UnknownMenuItem(missing);
        }

        var inactive = found.FirstOrDefault(item => !item.IsActive);
        return inactive is null ? Result.Success() : MenuItemErrors.Inactive(inactive.Id);
    }
}
