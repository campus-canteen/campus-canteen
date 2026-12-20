using System.Security.Claims;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Favourites.StarDish;

/// <summary><c>PUT /api/v1/me/favourites/{menuItemId}</c>: the signed-in student stars a dish (R43, README §7).</summary>
public static class StarDishEndpoint
{
    public const string Name = "StarDish";

    /// <summary>Maps onto the <c>/me</c> group: what belongs to the signed-in account.</summary>
    public static void Map(RouteGroupBuilder meGroup) =>
        meGroup.MapPut("/favourites/{menuItemId:guid}", HandleAsync).WithName(Name).RequireAuthorization(Policies.Student);

    private static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        [AsParameters] StarDishRequest request,
        ClaimsPrincipal user,
        ICommandHandler<StarDishCommand> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToCommand(user.AccountId()), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();
    }
}
