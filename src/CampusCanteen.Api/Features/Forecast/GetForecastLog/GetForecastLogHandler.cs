using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;
using CampusCanteen.Forecasting;

namespace CampusCanteen.Api.Features.Forecast.GetForecastLog;

/// <summary>
/// The forecast log for the administrator (README §10.8, D37, D51): every request logged on the canteen-local days
/// <c>from</c> to <c>to</c>, both included, as the rows of a CSV file. Only reads.
/// </summary>
public sealed class GetForecastLogHandler(IForecastLogReader log, CanteenClock clock)
    : IQueryHandler<GetForecastLogQuery, GetForecastLogResponse>
{
    public async Task<Result<GetForecastLogResponse>> HandleAsync(GetForecastLogQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query is not { From: { } from, To: { } to } || !IsValidRange(from, to))
        {
            return ForecastErrors.InvalidLogRange;
        }

        // A day is the canteen's: from its midnight to the next one, in UTC as the log stores it.
        var entries = await log.ListAsync(
            clock.ToUtc(from, TimeOnly.MinValue),
            clock.ToUtc(to.AddDays(1), TimeOnly.MinValue),
            cancellationToken);
        return GetForecastLogResponse.From(from, to, entries);
    }

    private static bool IsValidRange(DateOnly from, DateOnly to) =>
        from <= to && to.DayNumber - from.DayNumber < ForecastErrors.MaxLogDays;
}
