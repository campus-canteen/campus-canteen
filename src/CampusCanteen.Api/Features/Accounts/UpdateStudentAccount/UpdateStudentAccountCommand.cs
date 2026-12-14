namespace CampusCanteen.Api.Features.Accounts.UpdateStudentAccount;

/// <summary><paramref name="IsActive"/>: <c>false</c> deactivates the student, <c>true</c> reactivates; required.</summary>
public sealed record UpdateStudentAccountCommand(Guid Id, bool? IsActive);
