namespace CampusCanteen.Api.Features.Auth.SignIn;

public sealed record SignInRequest(string? Email, string? Password)
{
    public SignInCommand ToCommand() => new(Email, Password);
}
