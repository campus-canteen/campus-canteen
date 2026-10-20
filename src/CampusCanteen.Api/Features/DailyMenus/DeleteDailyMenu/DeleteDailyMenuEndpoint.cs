namespace CampusCanteen.Api.Features.DailyMenus.DeleteDailyMenu;

/// <summary>
/// <c>DELETE /api/daily-menus/{id}</c>: issue #16, owner M2 (README §7).
/// </summary>
/// <remarks>
/// Put this slice's request and response next to this file: <c>DeleteDailyMenuRequest.cs</c>, <c>DeleteDailyMenuResponse.cs</c>.
/// </remarks>
public static class DeleteDailyMenuEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        // TODO #16: group.MapDelete("/{id:guid}", HandleAsync).WithName("DeleteDailyMenu");
    }
}
