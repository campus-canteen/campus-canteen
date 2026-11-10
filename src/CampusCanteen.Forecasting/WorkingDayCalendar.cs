namespace CampusCanteen.Forecasting;

/// <summary>
/// The canteen's working days (README §10.3): Monday to Friday, except the configured holidays (<c>Canteen:Holidays</c>).
/// The forecast's series and its target days are working days only, so the weekly pattern has period 5.
/// </summary>
public sealed class WorkingDayCalendar(IEnumerable<DateOnly> holidays)
{
    private readonly HashSet<DateOnly> _holidays = [.. holidays];

    public bool IsWorkingDay(DateOnly date) =>
        date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday) && !_holidays.Contains(date);

    /// <summary>The first working day after <paramref name="date"/>.</summary>
    public DateOnly Next(DateOnly date)
    {
        var next = date.AddDays(1);
        while (!IsWorkingDay(next))
        {
            next = next.AddDays(1);
        }

        return next;
    }

    /// <summary>The last working day before <paramref name="date"/>.</summary>
    public DateOnly Previous(DateOnly date)
    {
        var previous = date.AddDays(-1);
        while (!IsWorkingDay(previous))
        {
            previous = previous.AddDays(-1);
        }

        return previous;
    }

    /// <summary>The working days from <paramref name="from"/> to <paramref name="to"/>, both included, oldest first.</summary>
    public IReadOnlyList<DateOnly> Between(DateOnly from, DateOnly to) =>
        [.. Enumerable.Range(0, Math.Max(0, to.DayNumber - from.DayNumber + 1)).Select(from.AddDays).Where(IsWorkingDay)];
}
