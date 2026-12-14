using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.Features.Accounts.Shared;

/// <summary>A student as the administrator sees it (R18 widened by D68): who it is and whether it may sign in.</summary>
public sealed record StudentAccountResponse(Guid Id, string Email, string Name, bool IsActive)
{
    public static StudentAccountResponse From(Account account)
    {
        ArgumentNullException.ThrowIfNull(account);
        return new(account.Id, account.Email, account.Name, account.IsActive);
    }

    public static StudentAccountResponse From(StudentAccountRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return new(row.Id, row.Email, row.Name, row.IsActive);
    }
}
