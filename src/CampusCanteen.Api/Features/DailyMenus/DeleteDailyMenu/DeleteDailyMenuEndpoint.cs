using System.Security.Claims;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.DailyMenus.DeleteDailyMenu;

/// <summary><c>DELETE /api/v1/daily-menus/{id}</c>: issue #16, rule R14 (README §7).</summary>
public static class DeleteDailyMenuEndpoint
{
    public const string Name = "DeleteDailyMenu";

    public static void Map(RouteGroupBuilder group) =>
        group.MapDelete("/{id:guid}", HandleAsync).WithName(Name).RequireAuthorization(Policies.Manager);

    private static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        [AsParameters] DeleteDailyMenuRequest request,
        ClaimsPrincipal user,
        ICommandHandler<DeleteDailyMenuCommand> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToCommand(user.AccountId()), cancellationToken);

        return result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();
    }
}
