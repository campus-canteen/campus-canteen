using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Features.Orders.PlaceOrder;

public sealed record PlaceOrderCommand(
    Guid StudentId,
    DateOnly MenuDate,
    TimeOnly PickupStart,
    IReadOnlyList<NewOrderLine> Lines,
    string? Language = null)
{
    /// <summary>The method as the request names it (D66), parsed by the handler; <c>null</c> is <c>AtCounter</c>.</summary>
    public string? Payment { get; init; }
}
