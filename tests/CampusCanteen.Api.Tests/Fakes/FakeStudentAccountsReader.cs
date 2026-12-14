using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>
/// <see cref="IStudentAccountsReader"/> that returns the page a test gives it (empty by default) and records what it was
/// asked for in <see cref="LastRequest"/>.
/// </summary>
public sealed class FakeStudentAccountsReader(StudentAccountsPage? page = null) : IStudentAccountsReader
{
    public (string? Search, int Skip, int Take)? LastRequest { get; private set; }

    public Task<StudentAccountsPage> GetAsync(string? search, int skip, int take, CancellationToken cancellationToken = default)
    {
        LastRequest = (search, skip, take);
        return Task.FromResult(page ?? new StudentAccountsPage([], 0));
    }
}
