namespace CampusCanteen.Api.Features.Accounts.UpdateStaffAccount;

public sealed record UpdateStaffAccountRequest(string? Role, bool? IsActive)
{
    public UpdateStaffAccountCommand ToCommand(Guid id, Guid byAccountId) => new(id, Role, IsActive) { ByAccountId = byAccountId };
}
