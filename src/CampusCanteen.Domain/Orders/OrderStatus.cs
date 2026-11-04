namespace CampusCanteen.Domain.Orders;

/// <summary>Stored as its number (the R11 index filters on <see cref="Cancelled"/>), so the values never change.</summary>
public enum OrderStatus
{
    Placed = 0,
    Cancelled = 1,
    PickedUp = 2,
    NoShow = 3
}
