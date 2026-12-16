using System.Security.Claims;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Orders.GetMySpending;

/// <summary><c>GET /api/v1/me/spending?from=&amp;to=</c>: UC-40, what the signed-in student has paid for their orders (README §7, R38, D42).</summary>
public static class GetMySpendingEndpoint
{
    public const string Name = "GetMySpending";

    /// <summary>Maps onto the <c>/me</c> group: what belongs to the signed-in account.</summary>
    public static void Map(RouteGroupBuilder meGroup) =>
        meGroup.MapGet("/spending", HandleAsync).WithName(Name).RequireAuthorization(Policies.Student);

    private static async Task<Results<Ok<GetMySpendingResponse>, ProblemHttpResult>> HandleAsync(
        [AsParameters] GetMySpendingRequest request,
        ClaimsPrincipal user,
        IQueryHandler<GetMySpendingQuery, GetMySpendingResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToQuery(user.AccountId()), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
