using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Features.MenuItems.GetMenuItemById;

public sealed record GetMenuItemByIdResponse(Guid Id, string Name, string Category, decimal Price, bool IsActive)
{
    public static GetMenuItemByIdResponse From(MenuItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return new(item.Id, item.Name, item.Category, item.Price.Amount, item.IsActive);
    }
}
