using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>
/// <see cref="IStudentSpendingReader"/> that returns the <see cref="StudentSpending"/> a test gives it, as given
/// (<see cref="StudentSpending.None"/> by default), and records what it was asked for in <see cref="LastRequest"/>.
/// </summary>
public sealed class FakeStudentSpendingReader(StudentSpending? spending = null) : IStudentSpendingReader
{
    /// <summary>The arguments of the last call, or <c>null</c> when the handler never asked.</summary>
    public (Guid StudentId, DateOnly From, DateOnly To, int TopDishes)? LastRequest { get; private set; }

    public Task<StudentSpending> GetAsync(
        Guid studentId,
        DateOnly from,
        DateOnly to,
        int topDishes,
        CancellationToken cancellationToken = default)
    {
        LastRequest = (studentId, from, to, topDishes);
        return Task.FromResult(spending ?? StudentSpending.None);
    }
}
