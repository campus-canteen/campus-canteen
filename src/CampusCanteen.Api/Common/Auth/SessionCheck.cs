using System.Security.Claims;

using CampusCanteen.Domain.Accounts;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace CampusCanteen.Api.Common.Auth;

/// <summary>
/// Checks a valid sign-in cookie against what is stored on every request (R18, R26, R44; ADR-042 <i>Administrator</i>,
/// D58, D78): a cookie whose session is gone (signed out, ended, idle for <see cref="AccountSession.IdleLimit"/>, or
/// issued before D78 with no session at all), or whose account no longer exists, was deactivated, changed role or
/// changed password since (its security stamp differs from the cookie's), is signed out, and the request goes on as
/// nobody's (a 401 on any route that needs an account). Costs two reads by primary key per request, and at most once an
/// hour a write of the session's last-seen instant.
/// </summary>
public static class SessionCheck
{
    public static async Task ValidateAsync(CookieValidatePrincipalContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        // The cookie handler only calls this with a principal it has just read from a valid cookie.
        var principal = context.Principal!;
        var services = context.HttpContext.RequestServices;
        var cancellationToken = context.HttpContext.RequestAborted;
        var nowUtc = services.GetRequiredService<TimeProvider>().GetUtcNow().UtcDateTime;

        var session = await LiveSessionAsync(services, principal, nowUtc, cancellationToken);
        if (session is not null && await AccountStillMatchesAsync(services, principal, cancellationToken))
        {
            if (session.IsDueToBeSeen(nowUtc))
            {
                await services.GetRequiredService<IAccountSessionRepository>().SeenAsync(session.Id, nowUtc, cancellationToken);
            }

            return;
        }

        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }

    private static async Task<AccountSession?> LiveSessionAsync(
        IServiceProvider services, ClaimsPrincipal principal, DateTime nowUtc, CancellationToken cancellationToken)
    {
        if (principal.SessionId() is not { } sessionId)
        {
            return null;
        }

        var session = await services.GetRequiredService<IAccountSessionRepository>().GetByIdAsync(sessionId, cancellationToken);
        return session.IsSuccess && session.Value.AccountId == principal.AccountId() && !session.Value.IsExpired(nowUtc)
            ? session.Value
            : null;
    }

    private static async Task<bool> AccountStillMatchesAsync(
        IServiceProvider services, ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        var account = await services.GetRequiredService<IAccountRepository>().GetByIdAsync(principal.AccountId(), cancellationToken);
        return account.IsSuccess
            && account.Value.IsActive
            && principal.IsInRole(account.Value.Role.ToString())
            && string.Equals(principal.SecurityStamp(), account.Value.SecurityStamp, StringComparison.Ordinal);
    }
}
