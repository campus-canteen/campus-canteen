using CampusCanteen.Api.Common;
using CampusCanteen.Domain.DailyMenus;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.DailyMenus.DeleteDailyMenu;

/// <summary><c>DELETE /api/v1/daily-menus/{id}</c>: issue #16 (README §7). "Menu has orders" (R14) arrives with Sprint 2 handlers.</summary>
public static class DeleteDailyMenuEndpoint
{
    public const string Name = "DeleteDailyMenu";

    public static void Map(RouteGroupBuilder group) =>
        group.MapDelete("/{id:guid}", HandleAsync).WithName(Name);

    private static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        [AsParameters] DeleteDailyMenuRequest request,
        IDailyMenuRepository repository,
        CancellationToken cancellationToken)
    {
        var deleted = await repository.DeleteAsync(request.Id, cancellationToken);

        return deleted.IsSuccess
            ? TypedResults.NoContent()
            : deleted.Error.ToProblem();
    }
}
