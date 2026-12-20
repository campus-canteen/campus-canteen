namespace CampusCanteen.Api.Features.Accounts.ChangePassword;

public sealed record ChangePasswordRequest(string? CurrentPassword, string? NewPassword)
{
    /// <param name="sessionId">Always there behind the session check (R44), which refuses a cookie without one.</param>
    public ChangePasswordCommand ToCommand(Guid accountId, Guid? sessionId) =>
        new(accountId, CurrentPassword, NewPassword, sessionId.GetValueOrDefault());
}
