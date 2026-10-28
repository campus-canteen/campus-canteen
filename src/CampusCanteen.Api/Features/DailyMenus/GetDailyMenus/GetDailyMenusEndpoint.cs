using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenus;

/// <summary><c>GET /api/v1/daily-menus?from=&amp;to=</c>: issue #14 (README §7).</summary>
public static class GetDailyMenusEndpoint
{
    public const string Name = "GetDailyMenus";

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/", HandleAsync).WithName(Name);

    private static async Task<Results<Ok<GetDailyMenusResponse>, ProblemHttpResult>> HandleAsync(
        [AsParameters] GetDailyMenusRequest request,
        IQueryHandler<GetDailyMenusQuery, GetDailyMenusResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToQuery(), cancellationToken);

        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
