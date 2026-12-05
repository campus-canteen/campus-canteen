using CampusCanteen.Domain.Carts;

namespace CampusCanteen.Api.Features.Carts.SaveCart;

/// <summary>The whole cart of one day (D60); the student is the signed-in account (D42), never a value the client sends.</summary>
public sealed record SaveCartRequest(
    DateOnly Date,
    TimeOnly? PickupStart,
    IReadOnlyList<SaveCartLineRequest>? Lines)
{
    public SaveCartCommand ToCommand(Guid studentId) =>
        new(studentId, Date, PickupStart, (Lines ?? []).Select(line => new CartLine(line.MenuItemId, line.Quantity)).ToArray());
}

/// <summary>
/// One dish of the cart. A value type on purpose, as <c>MenuEntryRequest</c>: a <c>null</c> element in <c>lines</c> then
/// fails JSON binding (400) instead of reaching <see cref="SaveCartRequest.ToCommand"/> as a null reference (500).
/// </summary>
public readonly record struct SaveCartLineRequest(Guid MenuItemId, int Quantity);
