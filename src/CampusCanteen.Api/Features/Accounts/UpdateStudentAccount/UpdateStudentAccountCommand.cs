namespace CampusCanteen.Api.Features.Accounts.UpdateStudentAccount;

/// <summary><paramref name="IsActive"/>: <c>false</c> deactivates the student, <c>true</c> reactivates; required.</summary>
public sealed record UpdateStudentAccountCommand(Guid Id, bool? IsActive)
{
    /// <summary>The staff account acting, from the sign-in cookie: the audit entry's actor (R45).</summary>
    public required Guid ByAccountId { get; init; }
}
