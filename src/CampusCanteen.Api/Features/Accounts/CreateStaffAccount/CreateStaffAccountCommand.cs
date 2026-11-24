namespace CampusCanteen.Api.Features.Accounts.CreateStaffAccount;

/// <summary><paramref name="Role"/>: <c>"Manager"</c> or <c>"CounterStaff"</c> (R18).</summary>
public sealed record CreateStaffAccountCommand(string? Email, string? Name, string? Password, string? Role);
