using System.Security.Claims;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Waitlists.GetMyWaitlist;

/// <summary><c>GET /api/v1/me/waitlist?date=</c>: the dishes the signed-in student waits for on a day (D70, README §7).</summary>
public static class GetMyWaitlistEndpoint
{
    public const string Name = "GetMyWaitlist";

    /// <summary>Maps onto the <c>/me</c> group: what belongs to the signed-in account.</summary>
    public static void Map(RouteGroupBuilder meGroup) =>
        meGroup.MapGet("/waitlist", HandleAsync).WithName(Name).RequireAuthorization(Policies.Student);

    private static async Task<Results<Ok<GetMyWaitlistResponse>, ProblemHttpResult>> HandleAsync(
        [AsParameters] GetMyWaitlistRequest request,
        ClaimsPrincipal user,
        IQueryHandler<GetMyWaitlistQuery, GetMyWaitlistResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToQuery(user.AccountId()), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
