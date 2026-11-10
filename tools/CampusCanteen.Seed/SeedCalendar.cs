namespace CampusCanteen.Seed;

/// <summary>
/// The canteen's calendar and clock for seeding, from the API's own settings (<c>Canteen:TimeZone</c>,
/// <c>Canteen:OrderCutoffLocal</c>, <c>Canteen:Holidays</c>), so seeded days are exactly the forecast's working days.
/// "Today" comes from <see cref="TimeProvider"/>, never the system clock directly.
/// </summary>
internal sealed class SeedCalendar(TimeZoneInfo timeZone, TimeOnly cutoff, IReadOnlySet<DateOnly> holidays)
{
    /// <summary>The 12 pickup windows from 12:00 to 15:00 (D3).</summary>
    public static readonly TimeOnly[] PickupStarts = [.. Enumerable.Range(0, 12).Select(i => new TimeOnly(12, 0).AddMinutes(15 * i))];

    public DateOnly Today(TimeProvider clock) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), timeZone).DateTime);

    public bool IsWorkingDay(DateOnly date) =>
        date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday) && !holidays.Contains(date);

    /// <summary>The working days of the <paramref name="weeks"/> weeks that end the day before <paramref name="today"/>.</summary>
    public IReadOnlyList<DateOnly> WorkingDaysBefore(DateOnly today, int weeks)
    {
        var first = today.AddDays(-7 * weeks);
        return [.. Enumerable.Range(0, today.DayNumber - first.DayNumber).Select(first.AddDays).Where(IsWorkingDay)];
    }

    public DateTime ToUtc(DateOnly day, TimeOnly time) =>
        TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(time), timeZone);

    public DateTime CutoffUtc(DateOnly day) => ToUtc(day, cutoff);

    /// <summary>A moment between 06:30 and the cutoff of that day, when a student placed the order (R1).</summary>
    public DateTime PlacedAtUtc(DateOnly day, Random random)
    {
        var open = new TimeOnly(6, 30);
        var minutes = random.Next((int)(cutoff - open).TotalMinutes);
        return ToUtc(day, open.AddMinutes(minutes));
    }
}
