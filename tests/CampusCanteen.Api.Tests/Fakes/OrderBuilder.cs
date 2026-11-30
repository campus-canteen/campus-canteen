using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>Valid orders for arranging handler tests, built through the real domain factory.</summary>
public static class OrderBuilder
{
    /// <summary>
    /// One portion of <paramref name="dishId"/> in the menu's first slot, reserved and booked on the menu as
    /// <c>PlaceOrder</c> leaves it.
    /// </summary>
    public static Order Placed(DailyMenu menu, Guid dishId, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(menu);

        var order = PlacedWithoutReservation(menu, dishId, clock);
        menu.ReservePortions(dishId, 1);
        menu.BookSlot(menu.Slots[0].Window.Start);
        return order;
    }

    /// <summary>
    /// An order of <paramref name="lines"/> in the menu's first slot, reserved and booked on the menu as <c>PlaceOrder</c>
    /// leaves it.
    /// </summary>
    public static Order Placed(DailyMenu menu, TimeProvider clock, params NewOrderLine[] lines)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(lines);

        var order = Order.Place(Guid.CreateVersion7(), menu.Date, menu.Slots[0].Window, clock.GetUtcNow().UtcDateTime, lines).Value;
        foreach (var line in lines)
        {
            menu.ReservePortions(line.MenuItemId, line.Quantity);
        }

        menu.BookSlot(menu.Slots[0].Window.Start);
        return order;
    }

    /// <summary>The same order, with nothing reserved on the menu (the menu no longer matches it).</summary>
    public static Order PlacedWithoutReservation(DailyMenu menu, Guid dishId, TimeProvider clock)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(clock);

        return Order.Place(
            Guid.CreateVersion7(),
            menu.Date,
            menu.Slots[0].Window,
            clock.GetUtcNow().UtcDateTime,
            [new NewOrderLine(dishId, 1)]).Value;
    }
}
