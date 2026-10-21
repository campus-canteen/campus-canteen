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

    public CanteenClock(TimeProvider timeProvider, IOptions<CanteenOptions> options)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(options);

        // The id is validated at startup (Program.cs, ValidateOnStart), so this lookup cannot fail on a live request.
        _timeProvider = timeProvider;
        _timeZone = TimeZoneInfo.FindSystemTimeZoneById(options.Value.TimeZone);
    }

    public DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(_timeProvider.GetUtcNow(), _timeZone).DateTime);
}
