using System.Security.Claims;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Orders.RateOrderDishes;

/// <summary><c>PUT /api/v1/orders/{id}/ratings</c>: the signed-in student rates dishes of their picked-up order, rule R31 (route 42, D65, README §7).</summary>
public static class RateOrderDishesEndpoint
{
    public const string Name = "RateOrderDishes";

    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("/{id:guid}/ratings", HandleAsync).WithName(Name).RequireAuthorization(Policies.Student);

    private static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        Guid id,
        RateOrderDishesRequest request,
        ClaimsPrincipal user,
        ICommandHandler<RateOrderDishesCommand> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToCommand(id, user.AccountId()), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();
    }
}
