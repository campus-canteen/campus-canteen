namespace CampusCanteen.Api.Features.Auth.SignIn;

public sealed record SignInRequest(string? Email, string? Password, string? Code = null)
{
    public SignInCommand ToCommand(string? clientAddress) => new(Email, Password, Code, clientAddress);
}
