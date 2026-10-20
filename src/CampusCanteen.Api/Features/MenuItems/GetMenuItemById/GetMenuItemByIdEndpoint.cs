namespace CampusCanteen.Api.Features.MenuItems.GetMenuItemById;

/// <summary>
/// <c>GET /api/menu-items/{id}</c>: issue #8, owner M5 (README §7).
/// </summary>
/// <remarks>
/// Put this slice's request and response next to this file: <c>GetMenuItemByIdRequest.cs</c>, <c>GetMenuItemByIdResponse.cs</c>.
/// </remarks>
public static class GetMenuItemByIdEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        // TODO #8: group.MapGet("/{id:guid}", HandleAsync).WithName("GetMenuItemById");
    }
}
