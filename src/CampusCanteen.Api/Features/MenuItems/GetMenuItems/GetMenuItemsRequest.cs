namespace CampusCanteen.Api.Features.MenuItems.GetMenuItems;

/// <summary>Optional query-string filters, bound with <c>[AsParameters]</c>.</summary>
public sealed record GetMenuItemsRequest(string? Category, bool? IsActive)
{
    public GetMenuItemsQuery ToQuery() => new(Category, IsActive);
}
