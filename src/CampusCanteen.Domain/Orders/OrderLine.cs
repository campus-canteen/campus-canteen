namespace CampusCanteen.Domain.Orders;

/// <summary>One dish of an order. Created only through <see cref="Order"/>.</summary>
public sealed class OrderLine
{
    private OrderLine(Guid id, Guid menuItemId, int quantity)
    {
        Id = id;
        MenuItemId = menuItemId;
        Quantity = quantity;
    }

    public Guid Id { get; }

    public Guid MenuItemId { get; }

    public int Quantity { get; private set; }

    /// <summary>Called by <see cref="Order.Change"/> with a quantity <see cref="Create"/> has already accepted.</summary>
    internal void ChangeQuantity(int quantity) => Quantity = quantity;

    internal static Result<OrderLine> Create(NewOrderLine input)
    {
        if (input.MenuItemId == Guid.Empty)
        {
            return OrderErrors.MenuItemRequired;
        }

        if (input.Quantity < 1)
        {
            return OrderErrors.InvalidQuantity;
        }

        return new OrderLine(Guid.CreateVersion7(), input.MenuItemId, input.Quantity);
    }
}
