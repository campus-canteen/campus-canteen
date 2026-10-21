namespace CampusCanteen.Api.Features.MenuItems.GetMenuItems;

/// <summary>
/// <c>GET /api/menu-items?category=&isActive=</c>: issue #9, owner M5 (README §7).
/// </summary>
/// <remarks>
/// Put this slice's request and response next to this file: <c>GetMenuItemsRequest.cs</c>, <c>GetMenuItemsResponse.cs</c>.
/// </remarks>
public static class GetMenuItemsEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        // TODO #9: group.MapGet("/", HandleAsync).WithName("GetMenuItems");
    }
}
