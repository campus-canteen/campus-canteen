using System.Security.Claims;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Waitlists.LeaveWaitlist;

/// <summary><c>DELETE /api/v1/me/waitlist?date=&amp;menuItemId=</c>: the signed-in student stops waiting for a dish (D70, README §7).</summary>
public static class LeaveWaitlistEndpoint
{
    public const string Name = "LeaveWaitlist";

    /// <summary>Maps onto the <c>/me</c> group: what belongs to the signed-in account.</summary>
    public static void Map(RouteGroupBuilder meGroup) =>
        meGroup.MapDelete("/waitlist", HandleAsync).WithName(Name).RequireAuthorization(Policies.Student);

    private static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        [AsParameters] LeaveWaitlistRequest request,
        ClaimsPrincipal user,
        ICommandHandler<LeaveWaitlistCommand> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToCommand(user.AccountId()), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();
    }
}
