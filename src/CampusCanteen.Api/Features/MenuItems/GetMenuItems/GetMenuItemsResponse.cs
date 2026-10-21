using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Features.MenuItems.GetMenuItems;

public sealed record GetMenuItemsResponse(IReadOnlyList<GetMenuItemsResponseItem> Items)
{
    public static GetMenuItemsResponse From(IEnumerable<MenuItem> items) =>
        new(items.Select(GetMenuItemsResponseItem.From).ToArray());
}

public sealed record GetMenuItemsResponseItem(Guid Id, string Name, string Category, decimal Price, bool IsActive)
{
    public static GetMenuItemsResponseItem From(MenuItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return new(item.Id, item.Name, item.Category, item.Price.Amount, item.IsActive);
    }
}
