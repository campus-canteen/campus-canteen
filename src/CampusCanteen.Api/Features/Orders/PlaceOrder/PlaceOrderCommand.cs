using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Features.Orders.PlaceOrder;

public sealed record PlaceOrderCommand(
    Guid StudentId,
    DateOnly MenuDate,
    TimeOnly PickupStart,
    IReadOnlyList<NewOrderLine> Lines,
    string? Language = null);
