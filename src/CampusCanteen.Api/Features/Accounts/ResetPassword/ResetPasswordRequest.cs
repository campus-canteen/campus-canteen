namespace CampusCanteen.Api.Features.Accounts.ResetPassword;

public sealed record ResetPasswordRequest(string? Email, string? Code, string? NewPassword)
{
    public ResetPasswordCommand ToCommand() => new(Email, Code, NewPassword);
}
