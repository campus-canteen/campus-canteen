using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Features.Orders.UpdateOrder;

/// <summary>The order as it is after the change, in <c>PlaceOrder</c>'s shape.</summary>
public sealed record UpdateOrderResponse(
    Guid Id,
    Guid StudentId,
    DateOnly MenuDate,
    TimeOnly PickupStart,
    IReadOnlyList<UpdateOrderLineResponse> Lines)
{
    public static UpdateOrderResponse From(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);
        return new(
            order.Id,
            order.StudentId,
            order.MenuDate,
            order.Pickup.Start,
            order.Lines.Select(line => new UpdateOrderLineResponse(line.MenuItemId, line.Quantity)).ToArray());
    }
}

public sealed record UpdateOrderLineResponse(Guid MenuItemId, int Quantity);
