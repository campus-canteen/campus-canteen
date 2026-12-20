using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Infrastructure.Persistence.Queries;

/// <summary>
/// The one definition of "demand" (D6): the order lines of orders that are <c>Placed</c>, <c>PickedUp</c> or
/// <c>NoShow</c>. Cancelled orders never count; no-shows do, because the food was cooked. <c>GetDailyReport</c> and the
/// forecast's daily series both start from here, so they always count the same portions (README §8.4).
/// </summary>
internal static class DemandQueries
{
    public static IQueryable<DemandLine> CountedLines(CampusCanteenDbContext context) =>
        from order in context.Orders
        where order.Status != OrderStatus.Cancelled
        from line in order.Lines
        select new DemandLine
        {
            MenuDate = order.MenuDate,
            MenuItemId = line.MenuItemId,
            StudentId = order.StudentId,
            Status = order.Status,
            Quantity = line.Quantity,
            UnitPrice = line.UnitPrice,
        };

    /// <summary>
    /// The demand a sold-out dish turned away (R19, D47): the recorded refusals of students who have no counted line of
    /// that dish on that date, so a student who got the dish after all (a portion came back) is not counted twice. The
    /// day report and the per-dish weights both start from here.
    /// </summary>
    public static IQueryable<SoldOutRefusal> TurnedAway(CampusCanteenDbContext context) =>
        context.SoldOutRefusals.Where(refusal => !CountedLines(context).Any(line =>
            line.MenuDate == refusal.MenuDate && line.MenuItemId == refusal.MenuItemId && line.StudentId == refusal.StudentId));
}

/// <summary>One counted order line. A class with init properties, so EF Core can translate queries on its members.</summary>
internal sealed class DemandLine
{
    public DateOnly MenuDate { get; init; }

    public Guid MenuItemId { get; init; }

    public Guid StudentId { get; init; }

    public OrderStatus Status { get; init; }

    public int Quantity { get; init; }

    /// <summary>The line's ordering-time price per portion (R32), in RON.</summary>
    public decimal UnitPrice { get; init; }
}
