using System.Security.Claims;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.DailyMenus.UpdateDailyMenu;

/// <summary><c>PUT /api/v1/daily-menus/{id}</c>: issue #15, rules R9 and R14 (README §7).</summary>
public static class UpdateDailyMenuEndpoint
{
    public const string Name = "UpdateDailyMenu";

    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("/{id:guid}", HandleAsync).WithName(Name).RequireAuthorization(Policies.Manager);

    private static async Task<Results<Ok<UpdateDailyMenuResponse>, ProblemHttpResult>> HandleAsync(
        Guid id,
        UpdateDailyMenuRequest request,
        ClaimsPrincipal user,
        ICommandHandler<UpdateDailyMenuCommand, UpdateDailyMenuResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToCommand(id, user.AccountId()), cancellationToken);

        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
