namespace CampusCanteen.Api.Features.MenuItems.CreateMenuItem;

public sealed record CreateMenuItemCommand(string? Name, string? Category, decimal Price);
