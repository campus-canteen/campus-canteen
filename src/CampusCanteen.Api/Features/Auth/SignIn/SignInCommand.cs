namespace CampusCanteen.Api.Features.Auth.SignIn;

/// <summary><paramref name="Code"/>: the administrator's 6-digit TOTP code (R17); ignored for every other role.</summary>
public sealed record SignInCommand(string? Email, string? Password, string? Code = null);
