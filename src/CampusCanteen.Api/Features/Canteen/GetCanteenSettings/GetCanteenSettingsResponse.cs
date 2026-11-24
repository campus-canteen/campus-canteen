using CampusCanteen.Api.Common;

namespace CampusCanteen.Api.Features.Canteen.GetCanteenSettings;

/// <summary>
/// The canteen's settings as the API sees them (D31): its time zone, the order cutoff (R1), today's date there, whether
/// today's orders are already closed, the canteen-local time now (to count down to the cutoff), and the default pickup hours, window length and window capacity (D3). A client
/// shows a menu date as closed when it is before <see cref="Today"/>, or is today and <see cref="TodayOrdersClosed"/> is
/// true, and builds a new menu's default slots from the pickup values; the API still decides every order and publish.
/// </summary>
public sealed record GetCanteenSettingsResponse(
    string TimeZone,
    TimeOnly OrderCutoffLocal,
    DateOnly Today,
    bool TodayOrdersClosed,
    TimeOnly NowLocal,
    TimeOnly PickupStartLocal,
    TimeOnly PickupEndLocal,
    int PickupWindowMinutes,
    int MaxOrdersPerWindow)
{
    public static GetCanteenSettingsResponse From(CanteenClock clock, CanteenOptions options)
    {
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(options);
        return new(
            clock.TimeZoneId,
            clock.OrderCutoffLocal,
            clock.Today,
            clock.IsPastCutoff(clock.Today),
            clock.NowLocal,
            options.PickupStartLocal,
            options.PickupEndLocal,
            options.PickupWindowMinutes,
            options.MaxOrdersPerWindow);
    }
}
