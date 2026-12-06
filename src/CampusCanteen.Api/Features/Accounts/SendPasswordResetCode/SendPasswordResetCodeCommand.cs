namespace CampusCanteen.Api.Features.Accounts.SendPasswordResetCode;

public sealed record SendPasswordResetCodeCommand(string? Email, string? Language = null);
