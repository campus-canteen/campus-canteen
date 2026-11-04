using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Features.Orders.PlaceOrder;

public sealed record PlaceOrderRequest(
    Guid StudentId,
    DateOnly MenuDate,
    TimeOnly PickupStart,
    IReadOnlyList<PlaceOrderLineRequest>? Lines)
{
    public PlaceOrderCommand ToCommand() =>
        new(StudentId, MenuDate, PickupStart, (Lines ?? []).Select(line => new NewOrderLine(line.MenuItemId, line.Quantity)).ToArray());
}

public sealed record PlaceOrderLineRequest(Guid MenuItemId, int Quantity);
