using System.Security.Claims;

using CampusCanteen.Domain.Accounts;

using Microsoft.AspNetCore.Authentication.Cookies;

namespace CampusCanteen.Api.Common.Auth;

/// <summary>
/// What the sign-in cookie carries (D42): the account's id, its role, since D58 the account's security stamp at sign-in
/// and, since D78, the id of its stored session (R44), nothing else.
/// </summary>
public static class AccountClaims
{
    /// <summary>The claim holding the account's security stamp; <see cref="SessionCheck"/> compares it with the stored one.</summary>
    public const string SecurityStampType = "CampusCanteen.SecurityStamp";

    /// <summary>The claim holding the session's id (R44); <see cref="SessionCheck"/> refuses a cookie whose session is gone.</summary>
    public const string SessionIdType = "CampusCanteen.SessionId";

    public static ClaimsPrincipal ToPrincipal(Guid accountId, AccountRole role, string securityStamp, Guid sessionId) =>
        new(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, accountId.ToString()),
                new Claim(ClaimTypes.Role, role.ToString()),
                new Claim(SecurityStampType, securityStamp),
                new Claim(SessionIdType, sessionId.ToString()),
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

    /// <summary>The session the cookie belongs to; <c>null</c> for a cookie issued before D78 or none at all.</summary>
    public static Guid? SessionId(this ClaimsPrincipal user)
    {
        ArgumentNullException.ThrowIfNull(user);
        return Guid.TryParse(user.FindFirstValue(SessionIdType), out var id) ? id : null;
    }
}
