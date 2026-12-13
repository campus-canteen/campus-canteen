namespace CampusCanteen.Domain.Orders;

/// <summary>
/// Input for one line of an order. The <see cref="Order"/> root validates it and creates the line. <see cref="UnitPrice"/>
/// is the dish's price when the order is placed or the dish is added (D66); a request leaves it at zero and the handler
/// sets it from the dish.
/// </summary>
public sealed record NewOrderLine(Guid MenuItemId, int Quantity)
{
    public decimal UnitPrice { get; init; }
}
