namespace CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;

/// <param name="IsActive"><c>false</c> deactivates, <c>true</c> reactivates, omitted keeps the current state.</param>
public sealed record UpdateMenuItemRequest(string? Name, string? Category, decimal Price, bool? IsActive)
{
    public UpdateMenuItemCommand ToCommand(Guid id) => new(id, Name, Category, Price, IsActive);
}
