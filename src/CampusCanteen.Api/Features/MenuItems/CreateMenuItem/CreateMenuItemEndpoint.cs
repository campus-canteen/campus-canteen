namespace CampusCanteen.Api.Features.MenuItems.CreateMenuItem;

/// <summary>
/// <c>POST /api/menu-items</c>: issue #7, owner M1 (README §7).
/// </summary>
/// <remarks>
/// Put this slice's request and response next to this file: <c>CreateMenuItemRequest.cs</c>, <c>CreateMenuItemResponse.cs</c>.
/// </remarks>
public static class CreateMenuItemEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        // TODO #7: group.MapPost("/", HandleAsync).WithName("CreateMenuItem");
    }
}
