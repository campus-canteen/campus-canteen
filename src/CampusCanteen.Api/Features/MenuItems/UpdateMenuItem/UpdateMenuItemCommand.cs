namespace CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;

/// <param name="IsActive"><c>null</c> keeps the current state.</param>
public sealed record UpdateMenuItemCommand(Guid Id, string? Name, string? Category, decimal Price, bool? IsActive);
