namespace CampusCanteen.Api.Features.MenuItems.DeleteMenuItem;

/// <summary>
/// <c>DELETE /api/menu-items/{id}</c>: issue #11, owner M1 (README §7).
/// </summary>
/// <remarks>
/// Put this slice's request and response next to this file: <c>DeleteMenuItemRequest.cs</c>, <c>DeleteMenuItemResponse.cs</c>.
/// </remarks>
public static class DeleteMenuItemEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        // TODO #11: group.MapDelete("/{id:guid}", HandleAsync).WithName("DeleteMenuItem");
    }
}
