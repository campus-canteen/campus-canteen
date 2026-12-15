using System.Security.Claims;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Waitlists.JoinWaitlist;

/// <summary><c>PUT /api/v1/me/waitlist</c>: the signed-in student waits for a sold-out dish (D70, README §7).</summary>
public static class JoinWaitlistEndpoint
{
    public const string Name = "JoinWaitlist";

    /// <summary>Maps onto the <c>/me</c> group: what belongs to the signed-in account.</summary>
    public static void Map(RouteGroupBuilder meGroup) =>
        meGroup.MapPut("/waitlist", HandleAsync).WithName(Name).RequireAuthorization(Policies.Student);

    private static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        JoinWaitlistRequest request,
        ClaimsPrincipal user,
        ICommandHandler<JoinWaitlistCommand> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToCommand(user.AccountId()), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();
    }
}
