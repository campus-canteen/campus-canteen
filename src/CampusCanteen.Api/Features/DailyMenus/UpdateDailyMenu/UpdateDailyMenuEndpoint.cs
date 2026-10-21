namespace CampusCanteen.Api.Features.DailyMenus.UpdateDailyMenu;

/// <summary>
/// <c>PUT /api/daily-menus/{id}</c>: issue #15, owner M2 (README §7).
/// </summary>
/// <remarks>
/// Put this slice's request and response next to this file: <c>UpdateDailyMenuRequest.cs</c>, <c>UpdateDailyMenuResponse.cs</c>.
/// </remarks>
public static class UpdateDailyMenuEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        // TODO #15: group.MapPut("/{id:guid}", HandleAsync).WithName("UpdateDailyMenu");
    }
}
