using CampusCanteen.Domain.Accounts;

using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Infrastructure.Persistence.Repositories;

/// <summary>
/// <see cref="IStudentAccountsReader"/> over <c>Accounts</c> (D68): the count, then one page, both in SQL, untracked.
/// The search is SQLite's <c>LIKE</c>, which ignores the case of ASCII letters (the emails are stored lower case); its
/// wildcards in what the administrator typed are escaped, so they match themselves.
/// </summary>
public sealed class EfStudentAccountsReader(CampusCanteenDbContext context) : IStudentAccountsReader
{
    private const string Escape = "\\";

    public async Task<StudentAccountsPage> GetAsync(string? search, int skip, int take, CancellationToken cancellationToken = default)
    {
        var students = context.Accounts.AsNoTracking().Where(a => a.Role == AccountRole.Student);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = "%" + EscapeLike(search.Trim()) + "%";
            students = students.Where(a => EF.Functions.Like(a.Name, pattern, Escape) || EF.Functions.Like(a.Email, pattern, Escape));
        }

        var total = await students.CountAsync(cancellationToken);
        var rows = await students
            .OrderBy(a => a.Name)
            .ThenBy(a => a.Email)
            .Skip(skip)
            .Take(take)
            .Select(a => new StudentAccountRow(a.Id, a.Email, a.Name, a.IsActive))
            .ToListAsync(cancellationToken);
        return new StudentAccountsPage(rows, total);
    }

    private static string EscapeLike(string text) =>
        text.Replace(Escape, Escape + Escape, StringComparison.Ordinal)
            .Replace("%", Escape + "%", StringComparison.Ordinal)
            .Replace("_", Escape + "_", StringComparison.Ordinal);
}
