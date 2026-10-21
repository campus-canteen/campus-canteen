namespace CampusCanteen.Domain.Orders;

/// <summary>Input for one line of an order. The <see cref="Order"/> root validates it and creates the line.</summary>
public sealed record NewOrderLine(Guid MenuItemId, int Quantity);
