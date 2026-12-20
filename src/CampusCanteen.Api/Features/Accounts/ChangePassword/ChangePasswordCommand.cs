namespace CampusCanteen.Api.Features.Accounts.ChangePassword;

/// <summary>
/// <paramref name="AccountId"/> is the signed-in account and <paramref name="SessionId"/> this session (the one kept, R44),
/// never values in the request (D42).
/// </summary>
public sealed record ChangePasswordCommand(Guid AccountId, string? CurrentPassword, string? NewPassword, Guid SessionId = default);
