namespace CampusCanteen.Api.Features.Accounts.SendRegistrationCode;

public sealed record SendRegistrationCodeRequest(string? Email, string? Name, string? Password, string? Language = null)
{
    public SendRegistrationCodeCommand ToCommand() => new(Email, Name, Password, Language);
}
