namespace CampusCanteen.Api.Features.Accounts.ChangePassword;

/// <summary><paramref name="AccountId"/> is the signed-in account, never a value in the request (D42).</summary>
public sealed record ChangePasswordCommand(Guid AccountId, string? CurrentPassword, string? NewPassword);
