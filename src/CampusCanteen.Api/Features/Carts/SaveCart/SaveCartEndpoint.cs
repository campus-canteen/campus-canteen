using System.Security.Claims;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Carts.SaveCart;

/// <summary><c>PUT /api/v1/cart</c>: the signed-in student saves a day's whole cart, rule R28 (route 36, D60, README §7).</summary>
public static class SaveCartEndpoint
{
    public const string Name = "SaveCart";

    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("/", HandleAsync).WithName(Name).RequireAuthorization(Policies.Student);

    private static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        SaveCartRequest request,
        ClaimsPrincipal user,
        ICommandHandler<SaveCartCommand> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToCommand(user.AccountId()), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();
    }
}
