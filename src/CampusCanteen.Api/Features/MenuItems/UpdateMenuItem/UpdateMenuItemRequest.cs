namespace CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;

/// <param name="IsActive"><c>false</c> deactivates, <c>true</c> reactivates, omitted keeps the current state.</param>
/// <param name="Description">At most 300 characters after trimming (R21); omitted keeps the current one, empty clears it.</param>
/// <param name="Allergens">Names from the EU's list of 14, any case (R22); omitted keeps the current ones, empty clears them.</param>
public sealed record UpdateMenuItemRequest(string? Name, string? Category, decimal Price, bool? IsActive, string? Description = null, IReadOnlyList<string?>? Allergens = null)
{
    public UpdateMenuItemCommand ToCommand(Guid id, Guid byAccountId) => new(id, Name, Category, Price, IsActive, Description, Allergens) { ByAccountId = byAccountId };
}
