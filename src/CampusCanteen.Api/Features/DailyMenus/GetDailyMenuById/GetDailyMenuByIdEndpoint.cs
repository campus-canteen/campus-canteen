namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenuById;

/// <summary>
/// <c>GET /api/daily-menus/{id}</c>: issue #13, owner M3 (README §7).
/// </summary>
/// <remarks>
/// Put this slice's request and response next to this file: <c>GetDailyMenuByIdRequest.cs</c>, <c>GetDailyMenuByIdResponse.cs</c>.
/// </remarks>
public static class GetDailyMenuByIdEndpoint
{
    public static void Map(RouteGroupBuilder group)
    {
        // TODO #13: group.MapGet("/{id:guid}", HandleAsync).WithName("GetDailyMenuById");
    }
}
