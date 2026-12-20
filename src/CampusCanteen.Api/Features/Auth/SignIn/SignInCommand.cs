namespace CampusCanteen.Api.Features.Auth.SignIn;

/// <summary>
/// <paramref name="Code"/>: the administrator's 6-digit TOTP code (R17); ignored for every other role.
/// <paramref name="ClientAddress"/>: where the request came from, for R30's count per address (<c>null</c> when unknown).
/// <paramref name="Device"/>: the session's device label (R44, <c>DeviceName</c>), <c>null</c> when unknown.
/// </summary>
public sealed record SignInCommand(string? Email, string? Password, string? Code = null, string? ClientAddress = null, string? Device = null);
