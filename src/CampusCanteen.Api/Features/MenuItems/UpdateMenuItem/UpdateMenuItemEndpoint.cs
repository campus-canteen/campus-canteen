namespace CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;

/// <summary>
/// <c>PUT /api/menu-items/{id}</c>: issue #10, owner M1 (README §7).
/// </summary>
/// <remarks>
/// Put this slice's request and response next to this file: <c>UpdateMenuItemRequest.cs</c>, <c>UpdateMenuItemResponse.cs</c>.
/// </remarks>
public static class UpdateMenuItemEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        // TODO #10: group.MapPut("/{id:guid}", HandleAsync).WithName("UpdateMenuItem");
    }
}
