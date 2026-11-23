using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.Features.Accounts.Shared;

/// <summary>An account as the API shows it: never its password hash. <c>Role</c> is the role's name (D42).</summary>
public sealed record AccountResponse(Guid Id, string Email, string Name, string Role)
{
    public static AccountResponse From(Account account)
    {
        ArgumentNullException.ThrowIfNull(account);
        return new(account.Id, account.Email, account.Name, account.Role.ToString());
    }
}
