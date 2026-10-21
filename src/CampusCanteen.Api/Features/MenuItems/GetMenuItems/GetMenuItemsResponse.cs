using CampusCanteen.Api.Common;
using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Features.MenuItems.GetMenuItems;

public static class GetMenuItemsResponse
{
    public static IReadOnlyList<MenuItemResponse> From(IEnumerable<MenuItem> items) =>
        items.Select(MenuItemResponse.From).ToArray();
}
