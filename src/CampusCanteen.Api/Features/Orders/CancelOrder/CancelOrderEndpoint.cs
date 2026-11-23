using System.Security.Claims;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Orders.CancelOrder;

public static class CancelOrderEndpoint
{
    public const string Name = "CancelOrder";

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/{id:guid}/cancel", HandleAsync).WithName(Name).RequireAuthorization(Policies.Student);

    private static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        [AsParameters] CancelOrderRequest request,
        ClaimsPrincipal user,
        ICommandHandler<CancelOrderCommand> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToCommand(user.AccountId()), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();
    }
}
