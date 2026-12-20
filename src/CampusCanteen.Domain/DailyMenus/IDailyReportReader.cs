namespace CampusCanteen.Domain.DailyMenus;

/// <summary>
/// The read side of UC-09 (<c>GetDailyReport</c>): what the kitchen needs for one day, as plain records. It never
/// loads an aggregate (README §8.1); the portions are counted the way the forecast counts them (D6).
/// </summary>
public interface IDailyReportReader
{
    /// <summary>
    /// The report of the menu published for <paramref name="date"/>: every dish on it with its stock and the portions
    /// ordered, split by order status (cancelled orders do not count), the portions turned away sold out (R19), and every
    /// pickup slot with its bookings.
    /// Fails with <c>DailyMenu.NotFound</c> (404) when no menu is published for the date.
    /// </summary>
    Task<Result<DailyReport>> GetAsync(DateOnly date, CancellationToken cancellationToken = default);
}

/// <param name="Dishes">Ordered by name.</param>
/// <param name="Slots">Ordered by start time.</param>
public sealed record DailyReport(Guid MenuId, DateOnly Date, IReadOnlyList<DailyReportDish> Dishes, IReadOnlyList<DailyReportSlot> Slots);

/// <summary>
/// One dish of the day. <paramref name="ToCollect"/>, <paramref name="PickedUp"/> and <paramref name="NoShow"/> are
/// portions in orders that are <c>Placed</c>, <c>PickedUp</c> and <c>NoShow</c>; <paramref name="Name"/> is
/// <c>null</c> when the dish no longer exists. <paramref name="TurnedAway"/> is the portions sold-out refusals asked for
/// (R19), of students who did not get the dish that day after all. <paramref name="NoShowValue"/> is what the
/// <c>NoShow</c> portions were ordered at, in RON: each line's quantity times its ordering-time price (R32).
/// </summary>
public sealed record DailyReportDish(
    Guid MenuItemId,
    string? Name,
    int PortionsTotal,
    int PortionsLeft,
    int ToCollect,
    int PickedUp,
    int NoShow,
    int TurnedAway,
    decimal NoShowValue);

public sealed record DailyReportSlot(TimeOnly Start, TimeOnly End, int Capacity, int Booked);
