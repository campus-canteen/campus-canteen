using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.Features.Accounts.Shared;

/// <summary>
/// What a sign-in or a password change hands its endpoint, which issues the cookie (D42, D58, D78): the account as the
/// API shows it, the security stamp and the session the cookie carries. Neither goes into a response body.
/// </summary>
public sealed record SignedInAccount(AccountResponse Account, string SecurityStamp, Guid SessionId)
{
    public static SignedInAccount From(Account account, Guid sessionId)
    {
        ArgumentNullException.ThrowIfNull(account);
        return new(AccountResponse.From(account), account.SecurityStamp, sessionId);
    }

    /// <summary>The cookie's principal for this account and session (ADR-042).</summary>
    public System.Security.Claims.ClaimsPrincipal ToPrincipal() =>
        Common.Auth.AccountClaims.ToPrincipal(Account.Id, Enum.Parse<AccountRole>(Account.Role), SecurityStamp, SessionId);
}
