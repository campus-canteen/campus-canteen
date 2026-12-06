namespace CampusCanteen.Api.Features.Accounts.SendPasswordResetCode;

public sealed record SendPasswordResetCodeRequest(string? Email, string? Language = null)
{
    public SendPasswordResetCodeCommand ToCommand() => new(Email, Language);
}
