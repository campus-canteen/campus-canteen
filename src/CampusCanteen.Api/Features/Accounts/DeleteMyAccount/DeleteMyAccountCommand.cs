namespace CampusCanteen.Api.Features.Accounts.DeleteMyAccount;

/// <summary><paramref name="StudentId"/> is the signed-in student (D42); <paramref name="Password"/> the current one.</summary>
public sealed record DeleteMyAccountCommand(Guid StudentId, string? Password);
