namespace CampusCanteen.Domain.DailyMenus;

/// <summary>
/// The read side of <c>GetPeriodReport</c>: the kitchen's figures summed over a canteen-local date range, as plain
/// records. It never loads an aggregate (README §8.1); portions are counted the way the day report counts them (D6, R19).
/// </summary>
public interface IPeriodReportReader
{
    /// <summary>
    /// The period report across <paramref name="from"/> to <paramref name="to"/> (both included): one row per day that
    /// has a menu (oldest first) and one row per dish on those menus (ordered by name). An empty period returns empty lists.
    /// </summary>
    Task<PeriodReport> GetAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
}

/// <param name="Days">Days that have a menu, oldest first.</param>
/// <param name="Dishes">Dishes on those menus, ordered by name.</param>
public sealed record PeriodReport(IReadOnlyList<PeriodReportDay> Days, IReadOnlyList<PeriodReportDish> Dishes);

/// <summary>
/// One day in the period. <paramref name="Ordered"/> counts portions in orders that are not cancelled (D6);
/// <paramref name="TurnedAway"/> counts portions sold-out refusals asked for (R19). <paramref name="NoShowValue"/> is what
/// the <c>NoShow</c> portions were ordered at, in RON (each line at its ordering-time price, R32).
/// </summary>
public sealed record PeriodReportDay(
    DateOnly Date,
    int Cooked,
    int Ordered,
    int PickedUp,
    int NoShow,
    int TurnedAway,
    decimal NoShowValue);

/// <summary>
/// One dish across the period. <paramref name="Name"/> and <paramref name="Category"/> are <c>null</c> when the dish
/// no longer exists. <paramref name="Ratings"/> counts the students' ratings of it (R31) on orders of the period's days,
/// <paramref name="ThumbsUp"/> those of them that are thumbs up. <paramref name="NoShowValue"/> is as the day's.
/// </summary>
public sealed record PeriodReportDish(
    Guid MenuItemId,
    string? Name,
    string? Category,
    int DaysOnMenu,
    int Cooked,
    int Ordered,
    int PickedUp,
    int NoShow,
    int TurnedAway,
    int ThumbsUp,
    int Ratings,
    decimal NoShowValue);
