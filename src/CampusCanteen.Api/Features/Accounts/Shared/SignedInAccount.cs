using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.Features.Accounts.Shared;

/// <summary>
/// What a sign-in or a password change hands its endpoint, which issues the cookie (D42, D58): the account as the API
/// shows it, and the security stamp the cookie carries. The stamp never goes into a response body.
/// </summary>
public sealed record SignedInAccount(AccountResponse Account, string SecurityStamp)
{
    public static SignedInAccount From(Account account)
    {
        ArgumentNullException.ThrowIfNull(account);
        return new(AccountResponse.From(account), account.SecurityStamp);
    }
}
