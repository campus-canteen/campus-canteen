namespace CampusCanteen.Api.Features.Accounts.SendRegistrationCode;

public sealed record SendRegistrationCodeRequest(string? Email, string? Name, string? Password)
{
    public SendRegistrationCodeCommand ToCommand() => new(Email, Name, Password);
}
