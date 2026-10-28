using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenu;

/// <summary><c>GET /api/v1/daily-menus/by-date/{date}</c>: brief slice UC-03, decision D12 (README §7).</summary>
public static class GetDailyMenuEndpoint
{
    public const string Name = "GetDailyMenu";

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/by-date/{date}", HandleAsync).WithName(Name);

    private static async Task<Results<Ok<GetDailyMenuResponse>, ProblemHttpResult>> HandleAsync(
        [AsParameters] GetDailyMenuRequest request,
        IQueryHandler<GetDailyMenuQuery, GetDailyMenuResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToQuery(), cancellationToken);

        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
