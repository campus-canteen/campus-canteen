namespace CampusCanteen.Api.Features.Accounts.CreateStaffAccount;

/// <summary><paramref name="Role"/>: <c>"Manager"</c> or <c>"CounterStaff"</c> (R18).</summary>
public sealed record CreateStaffAccountCommand(string? Email, string? Name, string? Password, string? Role)
{
    /// <summary>The staff account acting, from the sign-in cookie: the audit entry's actor (R45).</summary>
    public required Guid ByAccountId { get; init; }
}
