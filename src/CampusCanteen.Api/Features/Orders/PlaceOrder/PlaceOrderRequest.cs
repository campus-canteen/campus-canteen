using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Features.Orders.PlaceOrder;

/// <summary>
/// The body; the student is the signed-in account (D42), never a value the client sends. <c>Language</c> is the page's
/// (<c>ro</c>, <c>en</c> or <c>fr</c>, D57), the language of the confirmation email (D63); any other or none is English.
/// </summary>
public sealed record PlaceOrderRequest(
    DateOnly MenuDate,
    TimeOnly PickupStart,
    IReadOnlyList<PlaceOrderLineRequest>? Lines,
    string? Language = null)
{
    public PlaceOrderCommand ToCommand(Guid studentId) =>
        new(studentId, MenuDate, PickupStart, (Lines ?? []).Select(line => new NewOrderLine(line.MenuItemId, line.Quantity)).ToArray(), Language);
}

/// <summary>
/// One dish of the order. A value type on purpose (cqrs rule 7): a <c>null</c> element in <c>lines</c> then fails JSON
/// binding (400) instead of reaching <see cref="PlaceOrderRequest.ToCommand"/> as a null reference (500).
/// </summary>
public readonly record struct PlaceOrderLineRequest(Guid MenuItemId, int Quantity);
