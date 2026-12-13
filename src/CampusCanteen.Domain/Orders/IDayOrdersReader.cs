namespace CampusCanteen.Domain.Orders;

/// <summary>
/// The read side of <c>GetDayOrders</c> (UC-19): one menu date's orders for the counter, as plain records, never
/// tracked aggregates (README §8.1). Implemented in Infrastructure with one projection query.
/// </summary>
public interface IDayOrdersReader
{
    /// <summary>
    /// Every order of <paramref name="menuDate"/> that is not cancelled (placed, picked up, no-show), by pickup start,
    /// then the student's name. Never fails: a day without orders is an empty list.
    /// </summary>
    Task<IReadOnlyList<DayOrderRow>> GetAsync(DateOnly menuDate, CancellationToken cancellationToken = default);
}

/// <summary>
/// One order at the counter; <paramref name="StudentName"/> is <c>null</c> only if the account is gone;
/// <paramref name="Payment"/> says whether the counter still takes its money (R32).
/// </summary>
public sealed record DayOrderRow(
    Guid Id,
    string? StudentName,
    TimeOnly PickupStart,
    TimeOnly PickupEnd,
    OrderStatus Status,
    IReadOnlyList<DayOrderLine> Lines,
    OrderPayment Payment);

/// <summary>
/// One dish of the order; <paramref name="MenuItemName"/> is <c>null</c> when the dish no longer exists;
/// <paramref name="UnitPrice"/> is the line's own price (R32).
/// </summary>
public sealed record DayOrderLine(Guid MenuItemId, string? MenuItemName, int Quantity, decimal UnitPrice);
