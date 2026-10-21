namespace CampusCanteen.Domain.Orders;

public sealed class OrderLine
{
    public OrderLine(Guid id, Guid menuItemId, int quantity)
    {
        if (id == Guid.Empty || menuItemId == Guid.Empty || quantity < 1)
        {
            throw new ArgumentException("An order line requires valid IDs and a positive quantity.");
        }

        Id = id;
        MenuItemId = menuItemId;
        Quantity = quantity;
    }

    public Guid Id { get; }
    public Guid MenuItemId { get; }
    public int Quantity { get; }
}
