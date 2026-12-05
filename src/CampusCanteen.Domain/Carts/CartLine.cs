namespace CampusCanteen.Domain.Carts;

/// <summary>
/// One dish of a cart and how many portions the student means to order (D60). A value: kept as JSON with its cart, and
/// checked by <see cref="Cart"/>, never on its own.
/// </summary>
public sealed record CartLine(Guid MenuItemId, int Quantity);
