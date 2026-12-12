using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;
using CampusCanteen.Forecasting;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Features.Forecast.GetForecastAccuracy;

/// <summary>Evaluates the last ordered working days one day ahead without changing state or writing forecast logs (D52).</summary>
public sealed class GetForecastAccuracyHandler(
    IDemandSeriesSource seriesSource,
    IDemandForecaster forecaster,
    SeasonalNaiveForecaster baseline,
    WorkingDayCalendar calendar,
    CanteenClock clock,
    IOptions<AiOptions> aiOptions) : IQueryHandler<GetForecastAccuracyQuery, GetForecastAccuracyResponse>
{
    public async Task<Result<GetForecastAccuracyResponse>> HandleAsync(
        GetForecastAccuracyQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query.Days is < ForecastErrors.MinAccuracyDays or > ForecastErrors.MaxAccuracyDays)
        {
            return ForecastErrors.InvalidAccuracyDays;
        }

        var plan = ForecastPlan.For(clock.Today, clock.IsPastCutoff(clock.Today), 1, aiOptions.Value.HistoryWorkingDays, calendar);
        var totals = await seriesSource.GetDailyTotalsAsync(plan.HistoryFrom, plan.HistoryTo, cancellationToken);
        var series = plan.Series(totals, calendar);
        if (series.From is null)
        {
            return ForecastErrors.NotEnoughHistory(0, query.Days);
        }

        var dates = calendar.Between(series.From.Value, series.To!.Value);
        var targets = dates.Select((date, index) => (date, index))
            .Where(day => series.Values[day.index] > 0)
            .TakeLast(query.Days)
            .ToArray();
        if (targets.Length < query.Days)
        {
            return ForecastErrors.NotEnoughHistory(targets.Length, query.Days);
        }

        var periods = targets.Select(day => new BacktestPeriod(day.date, day.date)).ToArray();
        return Calculate(dates, series.Values, periods);
    }

    private Result<GetForecastAccuracyResponse> Calculate(
        IReadOnlyList<DateOnly> dates,
        int[] values,
        IReadOnlyList<BacktestPeriod> periods)
    {
        var primary = Backtest.Run(dates, values, periods, forecaster);
        if (primary.Failures.Count > 0)
        {
            if (forecaster is SeasonalNaiveForecaster)
            {
                return primary.Failures[0].Error;
            }

            var fallback = Backtest.Run(dates, values, periods, baseline);
            return fallback.Failures.Count > 0
                ? fallback.Failures[0].Error
                : GetForecastAccuracyResponse.From(fallback, fallback);
        }

        var baselineResult = forecaster is SeasonalNaiveForecaster
            ? primary
            : Backtest.Run(dates, values, periods, baseline);
        return baselineResult.Failures.Count > 0
            ? baselineResult.Failures[0].Error
            : GetForecastAccuracyResponse.From(primary, baselineResult);
    }
}
