namespace CampusCanteen.Api.Features.Accounts.ResetPassword;

public sealed record ResetPasswordCommand(string? Email, string? Code, string? NewPassword);
