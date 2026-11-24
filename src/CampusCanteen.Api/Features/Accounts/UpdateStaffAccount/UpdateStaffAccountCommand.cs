namespace CampusCanteen.Api.Features.Accounts.UpdateStaffAccount;

/// <summary><c>null</c> keeps the current value: <paramref name="Role"/> (<c>"Manager"</c> or <c>"CounterStaff"</c>), <paramref name="IsActive"/>.</summary>
public sealed record UpdateStaffAccountCommand(Guid Id, string? Role, bool? IsActive);
