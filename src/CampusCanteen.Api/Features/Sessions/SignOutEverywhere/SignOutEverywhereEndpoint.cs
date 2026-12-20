using System.Security.Claims;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Sessions.SignOutEverywhere;

/// <summary>
/// <c>DELETE /api/v1/me/sessions</c>: <i>Sign out everywhere</i> (R44, README §7); every role. After the handler
/// succeeds this session's cookie is removed too.
/// </summary>
public static class SignOutEverywhereEndpoint
{
    public const string Name = "SignOutEverywhere";

    /// <summary>Maps onto the <c>/me</c> group: what belongs to the signed-in account.</summary>
    public static void Map(RouteGroupBuilder meGroup) =>
        meGroup.MapDelete("/sessions", HandleAsync).WithName(Name);

    private static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        ClaimsPrincipal user,
        ICommandHandler<SignOutEverywhereCommand> handler,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new SignOutEverywhereCommand(user.AccountId()), cancellationToken);
        if (result.IsFailure)
        {
            return result.Error.ToProblem();
        }

        // The one thing the handler cannot do: clear this session's cookie (ADR-042, as SignOut).
        await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return TypedResults.NoContent();
    }
}
