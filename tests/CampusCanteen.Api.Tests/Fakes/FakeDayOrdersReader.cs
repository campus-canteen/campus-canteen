using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>
/// <see cref="IDayOrdersReader"/> that returns the rows a test gives it and records the date it was asked for, so a
/// query handler test checks the date and the mapping without a database.
/// </summary>
public sealed class FakeDayOrdersReader(IReadOnlyList<DayOrderRow>? rows = null) : IDayOrdersReader
{
    private readonly IReadOnlyList<DayOrderRow> _rows = rows ?? [];

    /// <summary>The date of the last call, or <c>null</c> when the handler never asked.</summary>
    public DateOnly? LastDate { get; private set; }

    public Task<IReadOnlyList<DayOrderRow>> GetAsync(DateOnly menuDate, CancellationToken cancellationToken = default)
    {
        LastDate = menuDate;
        return Task.FromResult(_rows);
    }
}
