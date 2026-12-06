namespace CampusCanteen.Api.Features.Accounts.ResetStaffPassword;

public sealed record ResetStaffPasswordRequest(string? Password)
{
    public ResetStaffPasswordCommand ToCommand(Guid id) => new(id, Password);
}
