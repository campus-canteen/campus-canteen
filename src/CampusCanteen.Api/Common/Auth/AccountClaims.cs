using System.Security.Claims;

using CampusCanteen.Domain.Accounts;

using Microsoft.AspNetCore.Authentication.Cookies;

namespace CampusCanteen.Api.Common.Auth;

/// <summary>What the sign-in cookie carries (D42): the account's id and its role, nothing else.</summary>
public static class AccountClaims
{
    public static ClaimsPrincipal ToPrincipal(Guid accountId, AccountRole role) =>
        new(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, accountId.ToString()),
                new Claim(ClaimTypes.Role, role.ToString()),
            ],
            CookieAuthenticationDefaults.AuthenticationScheme));

    /// <summary>The signed-in account's id. Only called behind <c>RequireAuthorization()</c>, where the claim always exists.</summary>
    public static Guid AccountId(this ClaimsPrincipal user)
    {
        ArgumentNullException.ThrowIfNull(user);
        return Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }
}
