using System.Security.Claims;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Orders.GetMyOrders;

/// <summary><c>GET /api/v1/me/orders?from=&amp;to=&amp;page=</c>: UC-08, the signed-in student's own orders (README §7, D42).</summary>
public static class GetMyOrdersEndpoint
{
    public const string Name = "GetMyOrders";

    /// <summary>Maps onto the <c>/me</c> group: what belongs to the signed-in account.</summary>
    public static void Map(RouteGroupBuilder meGroup) =>
        meGroup.MapGet("/orders", HandleAsync).WithName(Name).RequireAuthorization(Policies.Student);

    private static async Task<Results<Ok<GetMyOrdersResponse>, ProblemHttpResult>> HandleAsync(
        [AsParameters] GetMyOrdersRequest request,
        ClaimsPrincipal user,
        IQueryHandler<GetMyOrdersQuery, GetMyOrdersResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToQuery(user.AccountId()), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
