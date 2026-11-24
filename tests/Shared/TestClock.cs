namespace CampusCanteen.Testing;

/// <summary>
/// A hand-written <see cref="TimeProvider"/> whose "now" only moves when a test moves it. Times are given in canteen
/// local time (Europe/Bucharest), the way the rules are written. One file, linked into every test project.
/// </summary>
public sealed class TestClock : TimeProvider
{
    private static readonly TimeZoneInfo Bucharest = TimeZoneInfo.FindSystemTimeZoneById("Europe/Bucharest");

    private DateTimeOffset _utcNow;

    private TestClock(DateTimeOffset utcNow) => _utcNow = utcNow;

    /// <summary>A clock at the given canteen-local date and time.</summary>
    public static TestClock AtLocal(int year, int month, int day, int hour, int minute)
    {
        var local = new DateTime(year, month, day, hour, minute, 0, DateTimeKind.Unspecified);
        return new TestClock(new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(local, Bucharest)));
    }

    /// <summary>A clock at a UTC instant, for what is defined in UTC rather than canteen time (the RFC 6238 test vectors).</summary>
    public static TestClock AtUtc(DateTimeOffset utcNow) => new(utcNow.ToUniversalTime());

    /// <summary>Monday 2 Nov 2026, 09:30 in Bucharest: before that day's 10:00 cutoff.</summary>
    public static TestClock MondayMorning() => AtLocal(2026, 11, 2, 9, 30);

    public override DateTimeOffset GetUtcNow() => _utcNow;

    public void Advance(TimeSpan by) => _utcNow += by;
}
