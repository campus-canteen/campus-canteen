using CampusCanteen.Domain.Accounts;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace CampusCanteen.Api.Common.Auth;

/// <summary>
/// Checks a valid sign-in cookie against the stored account on every request (R18, ADR-042 <i>Administrator</i>): an
/// account that no longer exists, was deactivated, or whose role changed since it signed in is signed out, and the
/// request goes on as nobody's (a 401 on any route that needs an account). Costs one read by primary key per request.
/// </summary>
public static class SessionCheck
{
    public static async Task ValidateAsync(CookieValidatePrincipalContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        // The cookie handler only calls this with a principal it has just read from a valid cookie.
        var principal = context.Principal!;
        var accounts = context.HttpContext.RequestServices.GetRequiredService<IAccountRepository>();
        var account = await accounts.GetByIdAsync(principal.AccountId(), context.HttpContext.RequestAborted);
        if (account.IsSuccess && account.Value.IsActive && principal.IsInRole(account.Value.Role.ToString()))
        {
            return;
        }

        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }
}
