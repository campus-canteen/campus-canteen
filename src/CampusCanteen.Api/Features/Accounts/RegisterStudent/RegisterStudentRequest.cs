namespace CampusCanteen.Api.Features.Accounts.RegisterStudent;

public sealed record RegisterStudentRequest(string? Email, string? Name, string? Password)
{
    public RegisterStudentCommand ToCommand() => new(Email, Name, Password);
}
