namespace CampusCanteen.Api.Features.Accounts.DeleteMyAccount;

/// <summary>The body of <c>DELETE /me</c>: the current password, so a session left open can't delete the account.</summary>
public sealed record DeleteMyAccountRequest(string? Password)
{
    public DeleteMyAccountCommand ToCommand(Guid studentId) => new(studentId, Password);
}
