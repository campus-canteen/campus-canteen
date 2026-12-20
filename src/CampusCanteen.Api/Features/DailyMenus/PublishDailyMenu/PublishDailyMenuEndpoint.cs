using System.Security.Claims;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.DailyMenus.GetDailyMenuById;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;

/// <summary><c>POST /api/v1/daily-menus</c>: issue #12, rule R9 (README §7).</summary>
public static class PublishDailyMenuEndpoint
{
    public const string Name = "PublishDailyMenu";

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/", HandleAsync).WithName(Name).RequireAuthorization(Policies.Manager);

    private static async Task<Results<CreatedAtRoute<PublishDailyMenuResponse>, ProblemHttpResult>> HandleAsync(
        PublishDailyMenuRequest request,
        ClaimsPrincipal user,
        ICommandHandler<PublishDailyMenuCommand, PublishDailyMenuResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToCommand(user.AccountId()), cancellationToken);

        return result.IsSuccess ? TypedResults.CreatedAtRoute(result.Value, GetDailyMenuByIdEndpoint.Name, new { id = result.Value.Id }) : result.Error.ToProblem();
    }
}
