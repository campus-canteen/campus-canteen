using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.Features.Accounts.Shared;

/// <summary>A staff account as the administrator sees it (R18): <see cref="AccountResponse"/> plus whether it is active.</summary>
public sealed record StaffAccountResponse(Guid Id, string Email, string Name, string Role, bool IsActive)
{
    public static StaffAccountResponse From(Account account)
    {
        ArgumentNullException.ThrowIfNull(account);
        return new(account.Id, account.Email, account.Name, account.Role.ToString(), account.IsActive);
    }
}
