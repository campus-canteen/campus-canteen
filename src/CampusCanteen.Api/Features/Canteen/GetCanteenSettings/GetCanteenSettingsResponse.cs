using CampusCanteen.Api.Common;

namespace CampusCanteen.Api.Features.Canteen.GetCanteenSettings;

/// <summary>
/// The canteen's clock as the API sees it (D31): its time zone, the order cutoff (R1), today's date there, and whether
/// today's orders are already closed. A client shows a menu date as closed when it is before <see cref="Today"/>, or is
/// today and <see cref="TodayOrdersClosed"/> is true; the API still decides every order.
/// </summary>
public sealed record GetCanteenSettingsResponse(string TimeZone, TimeOnly OrderCutoffLocal, DateOnly Today, bool TodayOrdersClosed)
{
    public static GetCanteenSettingsResponse From(CanteenClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        return new(clock.TimeZoneId, clock.OrderCutoffLocal, clock.Today, clock.IsPastCutoff(clock.Today));
    }
}
