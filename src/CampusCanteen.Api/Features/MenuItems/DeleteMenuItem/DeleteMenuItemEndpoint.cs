using System.Security.Claims;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.MenuItems.DeleteMenuItem;

/// <summary><c>DELETE /api/v1/menu-items/{id}</c>: issue #11, rule R13 (README §7).</summary>
public static class DeleteMenuItemEndpoint
{
    public const string Name = "DeleteMenuItem";

    public static void Map(RouteGroupBuilder group) =>
        group.MapDelete("/{id:guid}", HandleAsync).WithName(Name).RequireAuthorization(Policies.Manager);

    private static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        [AsParameters] DeleteMenuItemRequest request,
        ClaimsPrincipal user,
        ICommandHandler<DeleteMenuItemCommand> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToCommand(user.AccountId()), cancellationToken);

        return result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();
    }
}
