namespace CampusCanteen.Api.Features.MenuItems.CreateMenuItem;

/// <param name="Description">Optional, at most 300 characters after trimming (R21).</param>
/// <param name="Allergens">Names from the EU's list of 14, any case (R22); omitted or empty is none.</param>
public sealed record CreateMenuItemRequest(string? Name, string? Category, decimal Price, string? Description = null, IReadOnlyList<string?>? Allergens = null)
{
    public CreateMenuItemCommand ToCommand(Guid byAccountId) => new(Name, Category, Price, Description, Allergens) { ByAccountId = byAccountId };
}
