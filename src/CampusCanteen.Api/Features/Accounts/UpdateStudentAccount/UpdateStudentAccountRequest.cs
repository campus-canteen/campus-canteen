namespace CampusCanteen.Api.Features.Accounts.UpdateStudentAccount;

public sealed record UpdateStudentAccountRequest(bool? IsActive)
{
    public UpdateStudentAccountCommand ToCommand(Guid id, Guid byAccountId) => new(id, IsActive) { ByAccountId = byAccountId };
}
