using System.Diagnostics.CodeAnalysis;

using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Domain.Orders;

/// <summary>
/// A student's lunch pre-order (aggregate root). Its status follows the state machine in README §4; every other
/// transition returns <c>Order.InvalidTransition</c>. Clock-dependent rules receive their instants from the caller.
/// </summary>
public sealed class Order
{
    private readonly List<OrderLine> _lines;

    private Order(Guid id, Guid studentId, DateOnly menuDate, PickupWindow pickup, DateTime placedAtUtc)
    {
        Id = id;
        StudentId = studentId;
        MenuDate = menuDate;
        Pickup = pickup;
        PlacedAtUtc = placedAtUtc;
        Status = OrderStatus.Placed;
        _lines = [];
    }

    // For EF Core materialisation only: EF fills Pickup (a complex property) and _lines afterwards.
    [ExcludeFromCodeCoverage(Justification = "Called only by EF Core; exercised by the integration tests (README §11).")]
    private Order(Guid id, Guid studentId, DateOnly menuDate, DateTime placedAtUtc, OrderStatus status)
        : this(id, studentId, menuDate, null!, placedAtUtc)
    {
        Status = status;
    }

    public Guid Id { get; }

    public Guid StudentId { get; }

    public DateOnly MenuDate { get; }

    public PickupWindow Pickup { get; private set; }

    public OrderStatus Status { get; private set; }

    public DateTime PlacedAtUtc { get; }

    public IReadOnlyList<OrderLine> Lines => _lines.AsReadOnly();

    /// <summary>How the order is paid (D66), set when it is placed and never changed.</summary>
    public OrderPayment Payment { get; private set; }

    /// <summary>The sum of the lines at the prices they were ordered at (D66).</summary>
    public decimal Total => _lines.Sum(line => line.Total);

    /// <summary>An order paid at the counter (<see cref="OrderPayment.AtCounter"/>).</summary>
    public static Result<Order> Place(
        Guid studentId,
        DateOnly menuDate,
        PickupWindow pickup,
        DateTime placedAtUtc,
        IEnumerable<NewOrderLine> lines) =>
        Place(new NewOrder(studentId, menuDate, pickup, placedAtUtc, lines));

    public static Result<Order> Place(NewOrder input)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(input.Pickup);
        ArgumentNullException.ThrowIfNull(input.Lines);

        if (input.PlacedAtUtc == default)
        {
            return OrderErrors.PlacedAtRequired;
        }

        EnsureUtc(input.PlacedAtUtc, "placedAtUtc");

        var newLines = CreateLines(input.StudentId, input.MenuDate, input.Lines);
        if (newLines.IsFailure)
        {
            return newLines.Error;
        }

        var order = new Order(Guid.CreateVersion7(), input.StudentId, input.MenuDate, input.Pickup, input.PlacedAtUtc)
        {
            Payment = input.Payment,
        };
        order._lines.AddRange(newLines.Value);
        return order;
    }

    /// <summary>
    /// D66: the payment method a request names, in any case; none (<c>null</c> or blank) is
    /// <see cref="OrderPayment.AtCounter"/>, so a client that predates payments keeps working. Anything else, a number
    /// included, is <c>Order.PaymentInvalid</c>.
    /// </summary>
    public static Result<OrderPayment> ParsePayment(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return OrderPayment.AtCounter;
        }

        var name = Enum.GetNames<OrderPayment>().FirstOrDefault(candidate => string.Equals(candidate, value.Trim(), StringComparison.OrdinalIgnoreCase));
        return name is null ? OrderErrors.PaymentInvalid : Enum.Parse<OrderPayment>(name);
    }

    /// <summary>
    /// What <see cref="Total"/> would be after <see cref="Change"/> with these lines: a dish already on the order keeps its
    /// price, a new one takes its line's <see cref="NewOrderLine.UnitPrice"/>. Lets a handler check the wallet before
    /// anything changes.
    /// </summary>
    public decimal TotalAfter(IEnumerable<NewOrderLine> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        return lines.Sum(line => line.Quantity * (_lines.Find(kept => kept.MenuItemId == line.MenuItemId)?.UnitPrice ?? line.UnitPrice));
    }

    /// <summary>
    /// The checks of <see cref="Place"/> that need only the request: a student, a menu date and at least one valid line
    /// per dish (UC-04 step 1). A handler runs it before reading any menu, so a malformed request is always a 400.
    /// </summary>
    public static Result CanPlace(Guid studentId, DateOnly menuDate, IEnumerable<NewOrderLine> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var newLines = CreateLines(studentId, menuDate, lines);
        return newLines.IsFailure ? newLines.Error : Result.Success();
    }

    /// <summary>
    /// The checks of <see cref="Change"/> that need only the request: at least one valid line per dish (UC-20 step 1).
    /// A handler runs it before reading anything stored, so a malformed request is always a 400.
    /// </summary>
    public static Result CanChange(IEnumerable<NewOrderLine> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var newLines = CreateLines([.. lines]);
        return newLines.IsFailure ? newLines.Error : Result.Success();
    }

    /// <summary>R20: only a <c>Placed</c> order, and only before the order cutoff of its menu date (the same moment as R2).</summary>
    public Result CanBeChanged(DateTime nowUtc, DateTime cutoffUtc)
    {
        EnsureUtc(nowUtc, nameof(nowUtc));
        EnsureUtc(cutoffUtc, nameof(cutoffUtc));

        if (Status != OrderStatus.Placed)
        {
            return OrderErrors.InvalidTransition(Status, OrderStatus.Placed);
        }

        return nowUtc >= cutoffUtc ? OrderErrors.OrdersClosed : Result.Success();
    }

    /// <summary>
    /// R20: replaces the dishes, their quantities and the pickup window; the menu date never changes. A dish kept keeps
    /// its line (and its id and price, D66) with the new quantity, a dish left out loses its line, a new dish gets one at
    /// its line's <see cref="NewOrderLine.UnitPrice"/>. The payment method never changes. All-or-nothing:
    /// on any error the order is left as it was. Stock and the window booking are the menu's, so the handler's job.
    /// </summary>
    public Result Change(IEnumerable<NewOrderLine> lines, PickupWindow pickup, DateTime nowUtc, DateTime cutoffUtc)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(pickup);

        var allowed = CanBeChanged(nowUtc, cutoffUtc);
        if (allowed.IsFailure)
        {
            return allowed.Error;
        }

        var newLines = CreateLines([.. lines]);
        if (newLines.IsFailure)
        {
            return newLines.Error;
        }

        ReplaceLines(newLines.Value);
        Pickup = pickup;
        return Result.Success();
    }

    /// <summary>R2: only a <c>Placed</c> order, and only before the order cutoff of its menu date.</summary>
    public Result Cancel(DateTime nowUtc, DateTime cutoffUtc)
    {
        EnsureUtc(nowUtc, nameof(nowUtc));
        EnsureUtc(cutoffUtc, nameof(cutoffUtc));

        if (Status != OrderStatus.Placed)
        {
            return OrderErrors.InvalidTransition(Status, OrderStatus.Cancelled);
        }

        if (nowUtc >= cutoffUtc)
        {
            return OrderErrors.CancelWindowClosed;
        }

        Status = OrderStatus.Cancelled;
        return Result.Success();
    }

    /// <summary>R7: only a <c>Placed</c> order, and only on its menu date.</summary>
    public Result MarkPickedUp(DateOnly todayLocal)
    {
        if (Status != OrderStatus.Placed)
        {
            return OrderErrors.InvalidTransition(Status, OrderStatus.PickedUp);
        }

        if (todayLocal != MenuDate)
        {
            return OrderErrors.NotOnMenuDate;
        }

        Status = OrderStatus.PickedUp;
        return Result.Success();
    }

    /// <summary>R6: only a <c>Placed</c> order, and only once its pickup window has ended.</summary>
    public Result MarkNoShow(DateTime nowUtc, DateTime pickupEndUtc)
    {
        EnsureUtc(nowUtc, nameof(nowUtc));
        EnsureUtc(pickupEndUtc, nameof(pickupEndUtc));

        if (Status != OrderStatus.Placed)
        {
            return OrderErrors.InvalidTransition(Status, OrderStatus.NoShow);
        }

        if (nowUtc < pickupEndUtc)
        {
            return OrderErrors.TooEarlyForNoShow;
        }

        Status = OrderStatus.NoShow;
        return Result.Success();
    }

    /// <summary>R27: only a <c>PickedUp</c> or <c>NoShow</c> order, and only on its menu date.</summary>
    public Result UndoMark(DateOnly todayLocal)
    {
        if (Status is not (OrderStatus.PickedUp or OrderStatus.NoShow))
        {
            return OrderErrors.InvalidTransition(Status, OrderStatus.Placed);
        }

        if (todayLocal != MenuDate)
        {
            return OrderErrors.NotOnMenuDate;
        }

        Status = OrderStatus.Placed;
        return Result.Success();
    }

    private static Result<IReadOnlyList<OrderLine>> CreateLines(Guid studentId, DateOnly menuDate, IEnumerable<NewOrderLine> lines)
    {
        if (studentId == Guid.Empty)
        {
            return OrderErrors.StudentRequired;
        }

        return menuDate == default ? OrderErrors.MenuDateRequired : CreateLines([.. lines]);
    }

    private static Result<IReadOnlyList<OrderLine>> CreateLines(List<NewOrderLine> lines)
    {
        var valid = ValidateLines(lines);
        return valid.IsFailure ? valid.Error : ResultList.CreateAll(lines, OrderLine.Create);
    }

    /// <summary>
    /// Keeps the line of every dish still ordered (its quantity changed in place, so EF Core updates the same row), drops
    /// the others and adds the new ones.
    /// </summary>
    private void ReplaceLines(IReadOnlyList<OrderLine> newLines)
    {
        _lines.RemoveAll(line => !newLines.Any(newLine => newLine.MenuItemId == line.MenuItemId));
        foreach (var newLine in newLines)
        {
            var kept = _lines.Find(line => line.MenuItemId == newLine.MenuItemId);
            if (kept is null)
            {
                _lines.Add(newLine);
            }
            else
            {
                kept.ChangeQuantity(newLine.Quantity);
            }
        }
    }

    private static Result ValidateLines(List<NewOrderLine> lines)
    {
        if (lines.Count == 0)
        {
            return OrderErrors.EmptyLines;
        }

        return lines.Select(l => l.MenuItemId).Distinct().Count() != lines.Count
            ? OrderErrors.DuplicateLine
            : Result.Success();
    }

    /// <summary>
    /// <see cref="DateTime"/> comparisons ignore <see cref="DateTime.Kind"/>, so a local instant would be silently compared
    /// with UTC ticks. Passing one is a bug in the caller, not an expected failure, hence an exception and not a Result.
    /// </summary>
    private static void EnsureUtc(DateTime value, string paramName)
    {
        if (value.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException($"Must be a UTC instant (Kind is {value.Kind}).", paramName);
        }
    }
}
