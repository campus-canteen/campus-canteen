namespace CampusCanteen.Api.Features.Accounts.ResetStaffPassword;

public sealed record ResetStaffPasswordCommand(Guid Id, string? Password)
{
    /// <summary>The staff account acting, from the sign-in cookie: the audit entry's actor (R45).</summary>
    public required Guid ByAccountId { get; init; }
}
