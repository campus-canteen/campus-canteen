namespace CampusCanteen.Api.Features.MenuItems.GetMenuItems;

/// <param name="Category">Trimmed, case-insensitive; <c>null</c> or blank means no filter.</param>
/// <param name="IsActive"><c>null</c> means no filter.</param>
public sealed record GetMenuItemsQuery(string? Category, bool? IsActive);
