using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Features.Orders.UpdateOrder;

/// <summary>
/// Changes order <paramref name="Id"/> of <paramref name="StudentId"/>, the signed-in student (D42), to the full new
/// <paramref name="Lines"/> and the window starting at <paramref name="PickupStart"/> (R20).
/// </summary>
public sealed record UpdateOrderCommand(
    Guid Id,
    Guid StudentId,
    TimeOnly PickupStart,
    IReadOnlyList<NewOrderLine> Lines);
