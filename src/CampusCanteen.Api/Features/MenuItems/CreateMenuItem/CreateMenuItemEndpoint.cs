using System.Security.Claims;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.MenuItems.GetMenuItemById;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.MenuItems.CreateMenuItem;

/// <summary><c>POST /api/v1/menu-items</c>: issue #7 (README §7).</summary>
public static class CreateMenuItemEndpoint
{
    public const string Name = "CreateMenuItem";

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/", HandleAsync).WithName(Name).RequireAuthorization(Policies.Manager);

    private static async Task<Results<CreatedAtRoute<CreateMenuItemResponse>, ProblemHttpResult>> HandleAsync(
        CreateMenuItemRequest request,
        ClaimsPrincipal user,
        ICommandHandler<CreateMenuItemCommand, CreateMenuItemResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToCommand(user.AccountId()), cancellationToken);

        return result.IsSuccess ? TypedResults.CreatedAtRoute(result.Value, GetMenuItemByIdEndpoint.Name, new { id = result.Value.Id }) : result.Error.ToProblem();
    }
}
