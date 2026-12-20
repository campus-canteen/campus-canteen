namespace CampusCanteen.Api.Features.Accounts.ResetStaffPassword;

public sealed record ResetStaffPasswordRequest(string? Password)
{
    public ResetStaffPasswordCommand ToCommand(Guid id, Guid byAccountId) => new(id, Password) { ByAccountId = byAccountId };
}
