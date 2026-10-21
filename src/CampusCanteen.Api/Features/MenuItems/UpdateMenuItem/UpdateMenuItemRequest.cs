namespace CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;

public sealed record UpdateMenuItemRequest(string? Name, string? Category, decimal Price, bool IsActive);
