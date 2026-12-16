namespace CampusCanteen.Domain.Orders;

/// <summary>
/// The read side of UC-40 (<c>GetMySpending</c>): what a student has paid for their orders (R38), as plain records. It
/// never loads an aggregate (README §8.1). An order counts when its money has left the student's hands: a <c>Wallet</c>
/// order that is not cancelled (charged when placed, a no-show's charge kept), or an <c>AtCounter</c> order that is
/// picked up. Its amount is the sum of its lines (unit price × quantity), in the month of its menu date.
/// </summary>
public interface IStudentSpendingReader
{
    /// <summary>
    /// The student's counted orders whose menu date is from <paramref name="from"/> to <paramref name="to"/> (both
    /// included). <see cref="StudentSpending.Months"/>: one row per calendar month that has a counted order, oldest first;
    /// a month with none is left out, so the caller reads a missing month as zeros.
    /// <see cref="StudentSpending.TopDishes"/>: the dishes of those orders, at most <paramref name="topDishes"/>, ordered
    /// by amount (highest first), then portions (most first), then name (ignoring case, a dish with no name last), then
    /// dish id. Never fails: a student with no counted order gets <see cref="StudentSpending.None"/>.
    /// </summary>
    Task<StudentSpending> GetAsync(
        Guid studentId,
        DateOnly from,
        DateOnly to,
        int topDishes,
        CancellationToken cancellationToken = default);
}

/// <param name="Months">Only the months with a counted order, oldest first.</param>
/// <param name="TopDishes">The dishes with the most money paid, in the order <see cref="IStudentSpendingReader.GetAsync"/> gives.</param>
public sealed record StudentSpending(IReadOnlyList<SpendingMonthRow> Months, IReadOnlyList<SpendingDishRow> TopDishes)
{
    /// <summary>Nothing paid in the period: no month, no dish.</summary>
    public static StudentSpending None { get; } = new([], []);
}

/// <summary>
/// One calendar month of menu dates: the money paid by wallet and at the counter, in RON, and how many orders counted
/// (<paramref name="Orders"/>, both methods together).
/// </summary>
public sealed record SpendingMonthRow(int Year, int Month, decimal Wallet, decimal AtCounter, int Orders);

/// <summary>
/// One dish of the counted orders: the portions paid for and their money in RON; <paramref name="Name"/> is <c>null</c>
/// when the dish no longer exists.
/// </summary>
public sealed record SpendingDishRow(Guid MenuItemId, string? Name, int Portions, decimal Amount);
