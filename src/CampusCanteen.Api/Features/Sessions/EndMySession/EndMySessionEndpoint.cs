using System.Security.Claims;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Sessions.EndMySession;

/// <summary><c>DELETE /api/v1/me/sessions/{id}</c>: the signed-in account ends one of its sessions (R44, README §7).</summary>
public static class EndMySessionEndpoint
{
    public const string Name = "EndMySession";

    /// <summary>Maps onto the <c>/me</c> group: what belongs to the signed-in account.</summary>
    public static void Map(RouteGroupBuilder meGroup) =>
        meGroup.MapDelete("/sessions/{id:guid}", HandleAsync).WithName(Name);

    private static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        [AsParameters] EndMySessionRequest request,
        ClaimsPrincipal user,
        ICommandHandler<EndMySessionCommand> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request.ToCommand(user.AccountId()), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();
    }
}
