namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenus;

/// <summary>
/// <c>GET /api/daily-menus?from=&to=</c>: issue #14, owner M3 (README §7).
/// </summary>
/// <remarks>
/// Put this slice's request and response next to this file: <c>GetDailyMenusRequest.cs</c>, <c>GetDailyMenusResponse.cs</c>.
/// </remarks>
public static class GetDailyMenusEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        // TODO #14: group.MapGet("/", HandleAsync).WithName("GetDailyMenus");
    }
}
