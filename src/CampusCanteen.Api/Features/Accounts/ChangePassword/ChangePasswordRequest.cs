namespace CampusCanteen.Api.Features.Accounts.ChangePassword;

public sealed record ChangePasswordRequest(string? CurrentPassword, string? NewPassword)
{
    public ChangePasswordCommand ToCommand(Guid accountId) => new(accountId, CurrentPassword, NewPassword);
}
