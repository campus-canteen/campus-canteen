using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Features.Orders.PlaceOrder;

public sealed record PlaceOrderResponse(
    Guid Id,
    Guid StudentId,
    DateOnly MenuDate,
    TimeOnly PickupStart,
    IReadOnlyList<PlaceOrderLineResponse> Lines,
    string Payment,
    decimal Total)
{
    public static PlaceOrderResponse From(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);
        return new(
            order.Id,
            order.StudentId,
            order.MenuDate,
            order.Pickup.Start,
            order.Lines.Select(line => new PlaceOrderLineResponse(line.MenuItemId, line.Quantity, line.UnitPrice)).ToArray(),
            order.Payment.ToString(),
            order.Total);
    }
}

public sealed record PlaceOrderLineResponse(Guid MenuItemId, int Quantity, decimal UnitPrice);
