using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.DailyMenus.GetDailyMenuById;

/// <summary><c>GET /api/v1/daily-menus/{id}</c>: issue #13 (README §7).</summary>
public static class GetDailyMenuByIdEndpoint
{
    public const string Name = "GetDailyMenuById";

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/{id:guid}", HandleAsync).WithName(Name);

    private static async Task<Results<Ok<GetDailyMenuByIdResponse>, ProblemHttpResult>> HandleAsync(
        [AsParameters] GetDailyMenuByIdRequest request,
        IQueryHandler<GetDailyMenuByIdQuery, GetDailyMenuByIdResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToQuery(), cancellationToken);

        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
