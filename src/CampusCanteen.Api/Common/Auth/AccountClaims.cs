using System.Security.Claims;

using CampusCanteen.Domain.Accounts;

using Microsoft.AspNetCore.Authentication.Cookies;

namespace CampusCanteen.Api.Common.Auth;

/// <summary>
/// What the sign-in cookie carries (D42): the account's id, its role and, since D58, the account's security stamp at
/// sign-in, nothing else.
/// </summary>
public static class AccountClaims
{
    /// <summary>The claim holding the account's security stamp; <see cref="SessionCheck"/> compares it with the stored one.</summary>
    public const string SecurityStampType = "CampusCanteen.SecurityStamp";

    public static ClaimsPrincipal ToPrincipal(Guid accountId, AccountRole role, string securityStamp) =>
        new(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, accountId.ToString()),
                new Claim(ClaimTypes.Role, role.ToString()),
                new Claim(SecurityStampType, securityStamp),
            ],
            CookieAuthenticationDefaults.AuthenticationScheme));

    /// <summary>The signed-in account's id. Only called behind <c>RequireAuthorization()</c>, where the claim always exists.</summary>
    public static Guid AccountId(this ClaimsPrincipal user)
    {
        ArgumentNullException.ThrowIfNull(user);
        return Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }

    /// <summary>The stamp the cookie was issued with; <c>null</c> for a cookie issued before D58.</summary>
    public static string? SecurityStamp(this ClaimsPrincipal user)
    {
        ArgumentNullException.ThrowIfNull(user);
        return user.FindFirstValue(SecurityStampType);
    }
}
