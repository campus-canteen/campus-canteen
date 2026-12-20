using System.Security.Claims;

using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Auth.SignOut;

/// <summary>
/// <c>POST /api/v1/auth/sign-out</c>: ends this session (R44) and clears the sign-in cookie; 204 whether or not anyone
/// was signed in, so it can always be called.
/// </summary>
public static class SignOutEndpoint
{
    public const string Name = "SignOut";

    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/sign-out", HandleAsync).WithName(Name).AllowAnonymous();

    private static async Task<NoContent> HandleAsync(
        ClaimsPrincipal user,
        ICommandHandler<SignOutCommand> handler,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        // A failure (the session removed meanwhile, a lost race) changes nothing for the caller: the cookie goes anyway.
        _ = await handler.HandleAsync(new SignOutCommand(user.SessionId()), cancellationToken);
        await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return TypedResults.NoContent();
    }
}
