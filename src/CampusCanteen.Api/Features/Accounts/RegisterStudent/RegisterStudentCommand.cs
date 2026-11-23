namespace CampusCanteen.Api.Features.Accounts.RegisterStudent;

public sealed record RegisterStudentCommand(string? Email, string? Name, string? Password);
