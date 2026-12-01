using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;

/// <param name="Allergens">Names from the EU's list of 14, in the list's order (R22); empty when none were entered.</param>
public sealed record UpdateMenuItemResponse(Guid Id, string Name, string Category, decimal Price, bool IsActive, string Description, IReadOnlyList<string> Allergens)
{
    public static UpdateMenuItemResponse From(MenuItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return new(item.Id, item.Name, item.Category, item.Price.Amount, item.IsActive, item.Description, AllergenList.Names(item.Allergens));
    }
}
