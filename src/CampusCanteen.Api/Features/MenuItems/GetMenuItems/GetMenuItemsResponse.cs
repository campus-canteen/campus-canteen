using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Features.MenuItems.GetMenuItems;

public sealed record GetMenuItemsResponse(IReadOnlyList<GetMenuItemsResponseItem> Items)
{
    public static GetMenuItemsResponse From(IEnumerable<MenuItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        return new(items.Select(GetMenuItemsResponseItem.From).ToArray());
    }
}
