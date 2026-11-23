namespace CampusCanteen.Api.Features.Auth.SignIn;

public sealed record SignInCommand(string? Email, string? Password);
