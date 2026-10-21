using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;

public sealed record UpdateMenuItemResponse(Guid Id, string Name, string Category, decimal Price, bool IsActive)
{
    public static UpdateMenuItemResponse From(MenuItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return new(item.Id, item.Name, item.Category, item.Price.Amount, item.IsActive);
    }
}
