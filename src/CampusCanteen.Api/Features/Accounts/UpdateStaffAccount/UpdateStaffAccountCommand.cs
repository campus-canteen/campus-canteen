namespace CampusCanteen.Api.Features.Accounts.UpdateStaffAccount;

/// <summary><c>null</c> keeps the current value: <paramref name="Role"/> (<c>"Manager"</c> or <c>"CounterStaff"</c>), <paramref name="IsActive"/>.</summary>
public sealed record UpdateStaffAccountCommand(Guid Id, string? Role, bool? IsActive)
{
    /// <summary>The staff account acting, from the sign-in cookie: the audit entry's actor (R45).</summary>
    public required Guid ByAccountId { get; init; }
}
