using CampusCanteen.Api.Common;
using CampusCanteen.Domain.Audit;
using CampusCanteen.Domain.Common;

namespace CampusCanteen.Api.Features.Audit.Shared;

/// <summary>
/// The canteen-local days the administrator asked for (R45), both included, and the UTC instants that bound them as the
/// log stores them: from the first day's midnight to the midnight after the last.
/// </summary>
public sealed record AuditPeriod(DateOnly From, DateOnly To, DateTime FromUtc, DateTime ToUtc)
{
    /// <summary>Both days given, <paramref name="from"/> not after <paramref name="to"/>, at most 366 days; else <c>Audit.InvalidPeriod</c>.</summary>
    public static Result<AuditPeriod> Check(DateOnly? from, DateOnly? to, CanteenClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);

        if (from is not { } first || to is not { } last || first > last || last.DayNumber - first.DayNumber >= AuditErrors.MaxPeriodDays)
        {
            return AuditErrors.InvalidPeriod;
        }

        return new AuditPeriod(first, last, clock.ToUtc(first, TimeOnly.MinValue), clock.ToUtc(last.AddDays(1), TimeOnly.MinValue));
    }
}
