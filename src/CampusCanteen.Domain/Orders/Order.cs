using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Domain.Orders;

public sealed class Order
{
    private readonly List<OrderLine> _lines;

    private Order(Guid id, Guid studentId, DateOnly menuDate, PickupWindow pickup, DateTime placedAtUtc, IEnumerable<OrderLine> lines)
    {
        Id = id;
        StudentId = studentId;
        MenuDate = menuDate;
        Pickup = pickup;
        PlacedAtUtc = placedAtUtc;
        Status = OrderStatus.Placed;
        _lines = lines.ToList();
    }

    public Guid Id { get; }
    public Guid StudentId { get; }
    public DateOnly MenuDate { get; }
    public PickupWindow Pickup { get; }
    public OrderStatus Status { get; private set; }
    public DateTime PlacedAtUtc { get; }
    public IReadOnlyList<OrderLine> Lines => _lines.AsReadOnly();

    public static Result<Order> Create(
        Guid id,
        Guid studentId,
        DateOnly menuDate,
        PickupWindow pickup,
        DateTime placedAtUtc,
        IEnumerable<OrderLine> lines)
    {
        if (id == Guid.Empty || studentId == Guid.Empty || menuDate == default)
        {
            return Error.Validation("Order.Invalid", "Order identity and menu date are required.");
        }

        ArgumentNullException.ThrowIfNull(pickup);
        ArgumentNullException.ThrowIfNull(lines);
        var lineList = lines.ToList();
        if (lineList.Count == 0) return Error.Validation("Order.EmptyLines", "An order needs at least one line.");
        if (lineList.Select(l => l.MenuItemId).Distinct().Count() != lineList.Count)
        {
            return Error.Validation("Order.DuplicateLine", "A dish can appear only once in an order.");
        }

        return new Order(id, studentId, menuDate, pickup, placedAtUtc, lineList);
    }

    public Result Cancel(DateTime nowUtc, DateTime cutoffUtc)
    {
        if (Status != OrderStatus.Placed)
        {
            return Error.Conflict("Order.InvalidTransition", "Only placed orders can be cancelled.");
        }

        if (nowUtc >= cutoffUtc)
        {
            return Error.BusinessRule("Order.CancelWindowClosed", "The cancellation window has closed.");
        }

        Status = OrderStatus.Cancelled;
        return Result.Success();
    }

    public Result MarkPickedUp(DateOnly todayLocal)
    {
        if (Status != OrderStatus.Placed)
        {
            return Error.Conflict("Order.InvalidTransition", "Only placed orders can be picked up.");
        }

        if (todayLocal != MenuDate)
        {
            return Error.Conflict("Order.InvalidTransition", "An order can only be picked up on its menu date.");
        }

        Status = OrderStatus.PickedUp;
        return Result.Success();
    }

    public Result MarkNoShow(DateTime nowUtc, DateTime pickupEndUtc)
    {
        if (Status != OrderStatus.Placed)
        {
            return Error.Conflict("Order.InvalidTransition", "Only placed orders can be marked as no-show.");
        }

        if (nowUtc <= pickupEndUtc)
        {
            return Error.BusinessRule("Order.TooEarlyForNoShow", "The pickup window has not ended.");
        }

        Status = OrderStatus.NoShow;
        return Result.Success();
    }
}
