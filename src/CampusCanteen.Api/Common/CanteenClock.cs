using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Common;

/// <summary>
/// The canteen's local calendar on top of <see cref="TimeProvider"/>. The server's own time zone never matters:
/// "today" is always the date in <see cref="CanteenOptions.TimeZone"/>, so a CI runner on UTC gets the same date as a developer laptop.
/// </summary>
public sealed class CanteenClock
{
    private readonly TimeProvider _timeProvider;
    private readonly TimeZoneInfo _timeZone;
    private readonly TimeOnly _orderCutoffLocal;

    public CanteenClock(TimeProvider timeProvider, IOptions<CanteenOptions> options)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(options);

        // The id is validated at startup (Program.cs, ValidateOnStart), so this lookup cannot fail on a live request.
        _timeProvider = timeProvider;
        _timeZone = TimeZoneInfo.FindSystemTimeZoneById(options.Value.TimeZone);
        _orderCutoffLocal = options.Value.OrderCutoffLocal;
    }

    /// <summary>The canteen's time-zone id (<c>Canteen:TimeZone</c>).</summary>
    public string TimeZoneId => _timeZone.Id;

    /// <summary>The order cutoff in canteen-local time (<c>Canteen:OrderCutoffLocal</c>, R1).</summary>
    public TimeOnly OrderCutoffLocal => _orderCutoffLocal;

    public DateOnly Today => DateOnly.FromDateTime(LocalNow);

    /// <summary>The canteen-local time of day now, to the whole second (what a client counts down from to the cutoff, D31).</summary>
    public TimeOnly NowLocal
    {
        get
        {
            var now = TimeOnly.FromDateTime(LocalNow);
            return new TimeOnly(now.Hour, now.Minute, now.Second);
        }
    }

    /// <summary>Now, as a UTC instant for the <c>Order</c> methods (they reject any other kind).</summary>
    public DateTime UtcNow => _timeProvider.GetUtcNow().UtcDateTime;

    /// <summary>A timestamp to measure a duration with <see cref="ElapsedSince"/> (the forecast log, D37).</summary>
    public long GetTimestamp() => _timeProvider.GetTimestamp();

    public TimeSpan ElapsedSince(long timestamp) => _timeProvider.GetElapsedTime(timestamp);

    /// <summary>
    /// Whether the order cutoff of <paramref name="date"/> (<c>Canteen:OrderCutoffLocal</c> on that date, canteen time)
    /// has passed. A past date is always past its cutoff (R1, R14).
    /// </summary>
    public bool IsPastCutoff(DateOnly date) => LocalNow >= date.ToDateTime(_orderCutoffLocal);

    /// <summary>The order cutoff of <paramref name="date"/> (R1, R2) as a UTC instant.</summary>
    public DateTime CutoffUtc(DateOnly date) =>
        TimeZoneInfo.ConvertTimeToUtc(date.ToDateTime(_orderCutoffLocal), _timeZone);

    /// <summary>A canteen-local <paramref name="time"/> on <paramref name="date"/> as a UTC instant (R6: end of a pickup window).</summary>
    public DateTime ToUtc(DateOnly date, TimeOnly time) =>
        TimeZoneInfo.ConvertTimeToUtc(date.ToDateTime(time), _timeZone);

    private DateTime LocalNow => TimeZoneInfo.ConvertTime(_timeProvider.GetUtcNow(), _timeZone).DateTime;
}
