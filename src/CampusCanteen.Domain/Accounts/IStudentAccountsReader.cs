namespace CampusCanteen.Domain.Accounts;

/// <summary>
/// The read side of the administrator's student list (R18 widened by D68): plain records, never tracked accounts
/// (README §8.1). Implemented in Infrastructure with one projection query per call.
/// </summary>
public interface IStudentAccountsReader
{
    /// <summary>
    /// The student accounts, active or not, by name then email; <paramref name="search"/> (trimmed; <c>null</c> or blank
    /// is every student) keeps those whose name or email contains it, ignoring case. <paramref name="skip"/> and
    /// <paramref name="take"/> cut one page out of them; <see cref="StudentAccountsPage.TotalCount"/> counts every match.
    /// Never fails: no match is an empty page.
    /// </summary>
    Task<StudentAccountsPage> GetAsync(string? search, int skip, int take, CancellationToken cancellationToken = default);
}

public sealed record StudentAccountsPage(IReadOnlyList<StudentAccountRow> Students, int TotalCount);

public sealed record StudentAccountRow(Guid Id, string Email, string Name, bool IsActive);
