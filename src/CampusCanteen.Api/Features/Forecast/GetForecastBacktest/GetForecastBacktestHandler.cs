using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;
using CampusCanteen.Forecasting;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Features.Forecast.GetForecastBacktest;

/// <summary>
/// The evidence behind the served forecaster (D73): the last <c>weeks</c> calendar weeks of the history, each forecast
/// from every working day before it, by the served forecaster, SSA with the configured settings, the seasonal median and
/// the seasonal-naive baseline, as the Evaluate tool does. Only reads; writes no forecast log (R10, D52).
/// </summary>
public sealed class GetForecastBacktestHandler(
    IDemandSeriesSource seriesSource,
    IDemandForecaster served,
    BacktestCandidates candidates,
    SeasonalNaiveForecaster baseline,
    WorkingDayCalendar calendar,
    CanteenClock clock,
    IOptions<AiOptions> aiOptions) : IQueryHandler<GetForecastBacktestQuery, GetForecastBacktestResponse>
{
    public async Task<Result<GetForecastBacktestResponse>> HandleAsync(
        GetForecastBacktestQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query.Weeks is < 1 or > ForecastErrors.MaxBacktestWeeks)
        {
            return ForecastErrors.InvalidBacktestWeeks;
        }

        var plan = ForecastPlan.For(clock.Today, clock.IsPastCutoff(clock.Today), 1, aiOptions.Value.HistoryWorkingDays, calendar);
        var totals = await seriesSource.GetDailyTotalsAsync(plan.HistoryFrom, plan.HistoryTo, cancellationToken);
        var series = plan.Series(totals, calendar);
        if (series.From is null)
        {
            return ForecastErrors.NotEnoughHistory(0, MinimumHistory);
        }

        var dates = calendar.Between(series.From.Value, series.To!.Value);
        var comparison = BacktestComparison.Of(
            Candidates().Select(forecaster => Backtest.Run(dates, series.Values, query.Weeks, forecaster)).ToArray());
        return comparison.Weeks.Count == 0
            ? ForecastErrors.NotEnoughHistory(series.Values.Length, MinimumHistory)
            : GetForecastBacktestResponse.From(served.Name, comparison);
    }

    /// <summary>A week before the first week compared, so the baseline has a week to copy.</summary>
    private const int MinimumHistory = 2 * SeasonalNaiveForecaster.Period;

    /// <summary>The served forecaster first, then the candidates and the baseline; each once, by name.</summary>
    private IEnumerable<IDemandForecaster> Candidates() =>
        new[] { served }.Concat(candidates.Forecasters).Append(baseline).DistinctBy(forecaster => forecaster.Name);
}
