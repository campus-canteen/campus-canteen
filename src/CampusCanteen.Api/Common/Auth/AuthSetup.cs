using CampusCanteen.Domain.Accounts;

using Microsoft.AspNetCore.Authentication.Cookies;

namespace CampusCanteen.Api.Common.Auth;

/// <summary>
/// Sign-in with an HTTP-only cookie (D42, ADR-042). The frontend reaches the API on the same origin (the dev server's
/// proxy), so the browser sends the cookie by itself and no token is ever visible to JavaScript.
/// </summary>
public static class AuthSetup
{
    public const string CookieName = "CampusCanteen.Auth";

    /// <param name="requireHttps">Outside Development (D69): the cookie is sent over HTTPS only (<see cref="HttpsSetup"/>).</param>
    public static IServiceCollection AddCanteenAuth(this IServiceCollection services, bool requireHttps)
    {
        services.AddSingleton<IPasswordHasher, IdentityPasswordHasher>();
        services.AddSingleton<TotpCodes>();
        services.AddSingleton<ISignInThrottle, SignInThrottle>();
        services.AddSingleton<IVerificationCodeGenerator, RandomVerificationCodes>();

        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = CookieName;
                options.Cookie.HttpOnly = true;

                // Never sent on a request started by another site: with JSON-only endpoints, that is the CSRF defence.
                options.Cookie.SameSite = SameSiteMode.Strict;
                // Secure always where HTTPS is required (D69); Development's plain http://localhost keeps it working.
                options.Cookie.SecurePolicy = requireHttps ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest;
                options.ExpireTimeSpan = TimeSpan.FromDays(14);
                options.SlidingExpiration = true;

                // An API answers 401 and 403; it never redirects to a sign-in page. Status code pages then write the
                // ProblemDetails with its code (RequestErrors).
                options.Events.OnRedirectToLogin = context => SetStatusAsync(context.Response, StatusCodes.Status401Unauthorized);
                options.Events.OnRedirectToAccessDenied = context => SetStatusAsync(context.Response, StatusCodes.Status403Forbidden);

                // R18: a deactivated account, or one whose role changed, is signed out at its next request.
                options.Events.OnValidatePrincipal = SessionCheck.ValidateAsync;
            });
        services.AddCanteenPolicies();

        return services;
    }

    private static Task SetStatusAsync(HttpResponse response, int statusCode)
    {
        response.StatusCode = statusCode;
        return Task.CompletedTask;
    }
}
