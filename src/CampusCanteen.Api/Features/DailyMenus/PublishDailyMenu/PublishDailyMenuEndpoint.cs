namespace CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;

/// <summary>
/// <c>POST /api/daily-menus</c>: issue #12, owner M2 (README §7).
/// </summary>
/// <remarks>
/// Put this slice's request and response next to this file: <c>PublishDailyMenuRequest.cs</c>, <c>PublishDailyMenuResponse.cs</c>.
/// </remarks>
public static class PublishDailyMenuEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        // TODO #12: group.MapPost("/", HandleAsync).WithName("PublishDailyMenu");
    }
}
