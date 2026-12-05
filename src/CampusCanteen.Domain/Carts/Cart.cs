using System.Diagnostics.CodeAnalysis;

namespace CampusCanteen.Domain.Carts;

/// <summary>
/// A student's cart for one menu date, for a new order (aggregate root, D60). It never holds portions or a window's
/// place: stock (R4) and the window's capacity (R3) are checked only when the order is placed. Its shape is checked here
/// (R28); whether the day's menu is open and has each dish and the window needs the menu and the clock, so the handler's.
/// </summary>
public sealed class Cart
{
    private List<CartLine> _lines;

    private Cart(Guid id, Guid studentId, DateOnly menuDate, TimeOnly? pickupStart, DateTime updatedAtUtc, List<CartLine> lines)
    {
        Id = id;
        StudentId = studentId;
        MenuDate = menuDate;
        PickupStart = pickupStart;
        UpdatedAtUtc = updatedAtUtc;
        _lines = lines;
    }

    // For EF Core materialisation only: EF fills _lines (a JSON complex collection) afterwards.
    [ExcludeFromCodeCoverage(Justification = "Called only by EF Core; exercised by the integration tests (README §11).")]
    private Cart(Guid id, Guid studentId, DateOnly menuDate, TimeOnly? pickupStart, DateTime updatedAtUtc)
        : this(id, studentId, menuDate, pickupStart, updatedAtUtc, [])
    {
    }

    public Guid Id { get; }

    public Guid StudentId { get; }

    public DateOnly MenuDate { get; }

    /// <summary>The start of the chosen pickup window, or <c>null</c> while none is chosen.</summary>
    public TimeOnly? PickupStart { get; private set; }

    public DateTime UpdatedAtUtc { get; private set; }

    public IReadOnlyList<CartLine> Lines => _lines.AsReadOnly();

    /// <summary>
    /// The checks of <see cref="Create"/> that need only the request (R28): a student, a menu date, each line with a dish
    /// and a quantity of at least 1, each dish once. No lines is valid: with no window it means "delete the cart".
    /// </summary>
    public static Result CanSave(Guid studentId, DateOnly menuDate, IEnumerable<CartLine> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        if (studentId == Guid.Empty)
        {
            return CartErrors.StudentRequired;
        }

        return menuDate == default ? CartErrors.MenuDateRequired : ValidateLines([.. lines]);
    }

    /// <summary>Whether a saved cart with these values would hold nothing, so saving it deletes the day's cart instead (D60).</summary>
    public static bool IsEmpty(TimeOnly? pickupStart, IEnumerable<CartLine> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);
        return pickupStart is null && !lines.Any();
    }

    public static Result<Cart> Create(
        Guid studentId,
        DateOnly menuDate,
        TimeOnly? pickupStart,
        IEnumerable<CartLine> lines,
        DateTime updatedAtUtc)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var newLines = lines.ToList();
        var valid = CanSave(studentId, menuDate, newLines);
        if (valid.IsFailure)
        {
            return valid.Error;
        }

        var stamped = CheckUpdatedAt(updatedAtUtc);
        return stamped.IsFailure
            ? stamped.Error
            : new Cart(Guid.CreateVersion7(), studentId, menuDate, pickupStart, updatedAtUtc, newLines);
    }

    /// <summary>The whole cart replaced by the student's latest save (the last save wins, D60). All-or-nothing.</summary>
    public Result Replace(IEnumerable<CartLine> lines, TimeOnly? pickupStart, DateTime updatedAtUtc)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var newLines = lines.ToList();
        var valid = ValidateLines(newLines);
        if (valid.IsFailure)
        {
            return valid.Error;
        }

        var stamped = CheckUpdatedAt(updatedAtUtc);
        if (stamped.IsFailure)
        {
            return stamped.Error;
        }

        // A new list, not the same one changed: EF Core compares the JSON collection with its snapshot.
        _lines = newLines;
        PickupStart = pickupStart;
        UpdatedAtUtc = updatedAtUtc;
        return Result.Success();
    }

    private static Result ValidateLines(List<CartLine> lines)
    {
        if (lines.Exists(line => line is null || line.MenuItemId == Guid.Empty))
        {
            return CartErrors.MenuItemRequired;
        }

        if (lines.Exists(line => line.Quantity < 1))
        {
            return CartErrors.InvalidQuantity;
        }

        return lines.Select(line => line.MenuItemId).Distinct().Count() != lines.Count
            ? CartErrors.DuplicateLine
            : Result.Success();
    }

    /// <summary>A local instant would be stored as if it were UTC: a bug in the caller, hence an exception (as <c>Order</c>).</summary>
    private static Result CheckUpdatedAt(DateTime updatedAtUtc)
    {
        if (updatedAtUtc == default)
        {
            return CartErrors.UpdatedAtRequired;
        }

        if (updatedAtUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException($"Must be a UTC instant (Kind is {updatedAtUtc.Kind}).", nameof(updatedAtUtc));
        }

        return Result.Success();
    }
}
