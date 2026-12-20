using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Infrastructure.Persistence.Queries;

/// <summary>The portions ordered of one dish on one day in orders of one status, and their value (<see cref="ReportQueries.Demand"/>).</summary>
internal sealed class DemandCount
{
    public DateOnly MenuDate { get; init; }

    public Guid MenuItemId { get; init; }

    public OrderStatus Status { get; init; }

    public int Portions { get; init; }

    /// <summary>The lines' quantities times their ordering-time prices (R32), in RON.</summary>
    public decimal Value { get; init; }
}
