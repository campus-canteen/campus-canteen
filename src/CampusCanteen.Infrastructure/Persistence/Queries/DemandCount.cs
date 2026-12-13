using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Infrastructure.Persistence.Queries;

/// <summary>The portions ordered of one dish on one day in orders of one status (<see cref="ReportQueries.Demand"/>).</summary>
internal sealed class DemandCount
{
    public DateOnly MenuDate { get; init; }

    public Guid MenuItemId { get; init; }

    public OrderStatus Status { get; init; }

    public int Portions { get; init; }
}
