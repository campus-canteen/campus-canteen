using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>
/// <see cref="IStudentOrdersReader"/> that returns the page a test gives it and records what it was asked for, so a
/// query handler test checks filters, paging and mapping without a database.
/// </summary>
public sealed class FakeStudentOrdersReader(StudentOrdersPage? page = null) : IStudentOrdersReader
{
    private readonly StudentOrdersPage _page = page ?? new StudentOrdersPage([], 0);

    /// <summary>The arguments of the last call, or <c>null</c> when the handler never asked.</summary>
    public (Guid StudentId, DateOnly? From, DateOnly? To, int Skip, int Take)? LastCall { get; private set; }

    public Task<StudentOrdersPage> GetAsync(
        Guid studentId,
        DateOnly? from,
        DateOnly? to,
        int skip,
        int take,
        CancellationToken cancellationToken = default)
    {
        LastCall = (studentId, from, to, skip, take);
        return Task.FromResult(_page);
    }
}
