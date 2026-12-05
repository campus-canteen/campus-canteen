namespace CampusCanteen.Api.Features.Accounts.SendRegistrationCode;

public sealed record SendRegistrationCodeCommand(string? Email, string? Name, string? Password, string? Language = null);
