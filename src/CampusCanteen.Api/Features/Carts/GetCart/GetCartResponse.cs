using CampusCanteen.Domain.Carts;

namespace CampusCanteen.Api.Features.Carts.GetCart;

/// <summary>A day's cart: the window chosen (or <c>null</c>) and the lines as saved (D60). No cart is no lines and no window.</summary>
public sealed record GetCartResponse(DateOnly Date, TimeOnly? PickupStart, IReadOnlyList<GetCartLineResponse> Lines)
{
    public static GetCartResponse Empty(DateOnly date) => new(date, null, []);

    public static GetCartResponse From(Cart cart)
    {
        ArgumentNullException.ThrowIfNull(cart);
        return new(
            cart.MenuDate,
            cart.PickupStart,
            cart.Lines.Select(line => new GetCartLineResponse(line.MenuItemId, line.Quantity)).ToArray());
    }
}

public sealed record GetCartLineResponse(Guid MenuItemId, int Quantity);
