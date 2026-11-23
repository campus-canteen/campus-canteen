using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Features.Auth.SignOut;

/// <summary>
/// <c>POST /api/v1/auth/sign-out</c>: clears the sign-in cookie; 204 whether or not anyone was signed in, so it can
/// always be called. It has no handler: nothing stored changes, the cookie is all there is (ADR-042).
/// </summary>
public static class SignOutEndpoint
{
    public const string Name = "SignOut";

    // Cast to Delegate: a method taking only HttpContext would otherwise bind as a RequestDelegate, and the 204 it
    // returns would be dropped (ASP0016).
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("/sign-out", (Delegate)HandleAsync).WithName(Name).AllowAnonymous();

    private static async Task<NoContent> HandleAsync(HttpContext httpContext)
    {
        await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return TypedResults.NoContent();
    }
}
