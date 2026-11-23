using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Features.Orders.PlaceOrder;

/// <summary>The body; the student is the signed-in account (D42), never a value the client sends.</summary>
public sealed record PlaceOrderRequest(
    DateOnly MenuDate,
    TimeOnly PickupStart,
    IReadOnlyList<PlaceOrderLineRequest>? Lines)
{
    public PlaceOrderCommand ToCommand(Guid studentId) =>
        new(studentId, MenuDate, PickupStart, (Lines ?? []).Select(line => new NewOrderLine(line.MenuItemId, line.Quantity)).ToArray());
}

public sealed record PlaceOrderLineRequest(Guid MenuItemId, int Quantity);
