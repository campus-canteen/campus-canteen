using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Domain.Orders;

/// <summary>Input for <see cref="Order.Place(NewOrder)"/>: everything a new order is made of (cqrs rule 12).</summary>
public sealed record NewOrder(
    Guid StudentId,
    DateOnly MenuDate,
    PickupWindow Pickup,
    DateTime PlacedAtUtc,
    IEnumerable<NewOrderLine> Lines,
    OrderPayment Payment = OrderPayment.AtCounter);
