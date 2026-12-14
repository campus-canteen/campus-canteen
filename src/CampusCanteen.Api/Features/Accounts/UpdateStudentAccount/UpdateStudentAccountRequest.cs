namespace CampusCanteen.Api.Features.Accounts.UpdateStudentAccount;

public sealed record UpdateStudentAccountRequest(bool? IsActive)
{
    public UpdateStudentAccountCommand ToCommand(Guid id) => new(id, IsActive);
}
