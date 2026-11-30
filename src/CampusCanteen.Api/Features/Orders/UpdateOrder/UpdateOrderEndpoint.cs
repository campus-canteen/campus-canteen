using System.Security.Claims;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Orders.UpdateOrder;

/// <summary><c>PUT /api/v1/orders/{id}</c>: the signed-in student changes their own order, rule R20 (README §7).</summary>
public static class UpdateOrderEndpoint
{
    public const string Name = "UpdateOrder";

    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("/{id:guid}", HandleAsync).WithName(Name).RequireAuthorization(Policies.Student);

    private static async Task<Results<Ok<UpdateOrderResponse>, ProblemHttpResult>> HandleAsync(
        Guid id,
        UpdateOrderRequest request,
        ClaimsPrincipal user,
        ICommandHandler<UpdateOrderCommand, UpdateOrderResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToCommand(id, user.AccountId()), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
