using System.Security.Claims;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;

/// <summary><c>PUT /api/v1/menu-items/{id}</c>: issue #10 (README §7).</summary>
public static class UpdateMenuItemEndpoint
{
    public const string Name = "UpdateMenuItem";

    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("/{id:guid}", HandleAsync).WithName(Name).RequireAuthorization(Policies.Manager);

    private static async Task<Results<Ok<UpdateMenuItemResponse>, ProblemHttpResult>> HandleAsync(
        Guid id,
        UpdateMenuItemRequest request,
        ClaimsPrincipal user,
        ICommandHandler<UpdateMenuItemCommand, UpdateMenuItemResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToCommand(id, user.AccountId()), cancellationToken);

        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
