using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Features.Orders.UpdateOrder;

/// <summary>
/// The body: the window and the <b>full</b> new list of dishes, as <c>PlaceOrder</c> without the date, which never changes.
/// The student is the signed-in account (D42), never a value the client sends.
/// </summary>
public sealed record UpdateOrderRequest(
    TimeOnly PickupStart,
    IReadOnlyList<UpdateOrderLineRequest>? Lines)
{
    public UpdateOrderCommand ToCommand(Guid id, Guid studentId) =>
        new(id, studentId, PickupStart, (Lines ?? []).Select(line => new NewOrderLine(line.MenuItemId, line.Quantity)).ToArray());
}

public sealed record UpdateOrderLineRequest(Guid MenuItemId, int Quantity);
