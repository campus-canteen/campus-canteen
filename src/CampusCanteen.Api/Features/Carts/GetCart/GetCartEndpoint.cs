using System.Security.Claims;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Carts.GetCart;

/// <summary><c>GET /api/v1/cart?date=</c>: the signed-in student's cart for a menu date (route 35, D60, README §7).</summary>
public static class GetCartEndpoint
{
    public const string Name = "GetCart";

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/", HandleAsync).WithName(Name).RequireAuthorization(Policies.Student);

    private static async Task<Results<Ok<GetCartResponse>, ProblemHttpResult>> HandleAsync(
        [AsParameters] GetCartRequest request,
        ClaimsPrincipal user,
        IQueryHandler<GetCartQuery, GetCartResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToQuery(user.AccountId()), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
