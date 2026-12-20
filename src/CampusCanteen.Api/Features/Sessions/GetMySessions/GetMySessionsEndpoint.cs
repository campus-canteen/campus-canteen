using System.Security.Claims;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Sessions.GetMySessions;

/// <summary><c>GET /api/v1/me/sessions</c>: the signed-in account's open sessions (R44, README §7); every role.</summary>
public static class GetMySessionsEndpoint
{
    public const string Name = "GetMySessions";

    /// <summary>Maps onto the <c>/me</c> group: what belongs to the signed-in account.</summary>
    public static void Map(RouteGroupBuilder meGroup) =>
        meGroup.MapGet("/sessions", HandleAsync).WithName(Name);

    private static async Task<Results<Ok<GetMySessionsResponse>, ProblemHttpResult>> HandleAsync(
        ClaimsPrincipal user,
        IQueryHandler<GetMySessionsQuery, GetMySessionsResponse> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetMySessionsQuery(user.AccountId(), user.SessionId()), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }
}
