using CampusCanteen.Api.Common;
using CampusCanteen.Domain.DailyMenus;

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
        IDailyMenuRepository repository,
        CancellationToken cancellationToken)
    {
        var menu = await repository.GetByIdAsync(request.Id, cancellationToken);

        return menu.IsSuccess
            ? TypedResults.Ok(GetDailyMenuByIdResponse.From(menu.Value))
            : menu.Error.ToProblem();
    }
}
