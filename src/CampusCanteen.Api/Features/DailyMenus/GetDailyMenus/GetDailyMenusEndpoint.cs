using CampusCanteen.Api.Common;
using CampusCanteen.Domain.DailyMenus;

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
        IDailyMenuRepository repository,
        CancellationToken cancellationToken)
    {
        if (request.From > request.To)
        {
            return DailyMenuErrors.InvalidDateRange.ToProblem();
        }

        var menus = await repository.GetAllAsync(request.From, request.To, cancellationToken);

        return TypedResults.Ok(GetDailyMenusResponse.From(menus));
    }
}
