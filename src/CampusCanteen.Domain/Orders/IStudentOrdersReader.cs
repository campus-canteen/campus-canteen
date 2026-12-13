namespace CampusCanteen.Domain.Orders;

/// <summary>
/// The read side of UC-08 (<c>GetMyOrders</c>): a student's orders as plain records, never tracked aggregates
/// (README §8.1). Implemented in Infrastructure with one projection query.
/// </summary>
public interface IStudentOrdersReader
{
    /// <summary>
    /// The student's orders whose menu date is in the inclusive range (either bound optional), newest menu date first,
    /// then the most recently placed; <paramref name="skip"/> and <paramref name="take"/> cut one page out of them.
    /// <see cref="StudentOrdersPage.TotalCount"/> counts every match. Never fails: no match is an empty page.
    /// </summary>
    Task<StudentOrdersPage> GetAsync(
        Guid studentId,
        DateOnly? from,
        DateOnly? to,
        int skip,
        int take,
        CancellationToken cancellationToken = default);
}

public sealed record StudentOrdersPage(IReadOnlyList<StudentOrderRow> Orders, int TotalCount);

public sealed record StudentOrderRow(
    Guid Id,
    DateOnly MenuDate,
    TimeOnly PickupStart,
    TimeOnly PickupEnd,
    OrderStatus Status,
    DateTime PlacedAtUtc,
    IReadOnlyList<StudentOrderLineRow> Lines,
    OrderPayment Payment);

/// <summary>
/// One dish of the order; <paramref name="MenuItemName"/> is <c>null</c> when the dish no longer exists.
/// <paramref name="Liked"/> is the student's rating of it (R31): <c>true</c> thumbs up, <c>false</c> down, <c>null</c> none.
/// <paramref name="UnitPrice"/> is the line's own price (R32).
/// </summary>
public sealed record StudentOrderLineRow(Guid MenuItemId, string? MenuItemName, int Quantity, bool? Liked, decimal UnitPrice);
