using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Features.MenuItems.CreateMenuItem;

public sealed record CreateMenuItemResponse(Guid Id, string Name, string Category, decimal Price, bool IsActive)
{
    public static CreateMenuItemResponse From(MenuItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return new(item.Id, item.Name, item.Category, item.Price.Amount, item.IsActive);
    }
}
