namespace CampusCanteen.Api.Features.Accounts.ResetStaffPassword;

public sealed record ResetStaffPasswordCommand(Guid Id, string? Password);
