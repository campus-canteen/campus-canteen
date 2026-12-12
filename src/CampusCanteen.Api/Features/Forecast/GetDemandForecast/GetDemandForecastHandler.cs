using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Common;
using CampusCanteen.Forecasting;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Features.Forecast.GetDemandForecast;

/// <summary>
/// UC-10: the portions for the next working days (README §10, ml-forecasting skill). Reads the daily series up to the
/// last finished working day, asks the configured forecaster, falls back to the seasonal-naive baseline when it cannot
/// answer (§8.3), splits each target day over its published menu by the dishes' weights (D45), and writes one telemetry
/// row to the forecast log (D37). It changes no menu, stock or order (R10).
/// </summary>
public sealed class GetDemandForecastHandler(
    IDemandSeriesSource seriesSource,
    IDishDemandSource dishSource,
    IDemandForecaster forecaster,
    SeasonalNaiveForecaster baseline,
    WorkingDayCalendar calendar,
    CanteenClock clock,
    IOptions<AiOptions> aiOptions,
    HostInfo host,
    IForecastLog log) : IQueryHandler<GetDemandForecastQuery, GetDemandForecastResponse>
{
    public async Task<Result<GetDemandForecastResponse>> HandleAsync(GetDemandForecastQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var started = clock.GetTimestamp();
        var run = query.Days is < 1 or > ForecastErrors.MaxDays
            ? new ForecastRun(ForecastErrors.InvalidDays)
            : await ForecastAsync(query.Days, cancellationToken);

        await log.WriteAsync(LogEntry(query.Days, run, clock.ElapsedSince(started)), cancellationToken);
        return run.Result;
    }

    private async Task<ForecastRun> ForecastAsync(int days, CancellationToken cancellationToken)
    {
        var plan = ForecastPlan.For(clock.Today, clock.IsPastCutoff(clock.Today), days, aiOptions.Value.HistoryWorkingDays, calendar);
        var totals = await seriesSource.GetDailyTotalsAsync(plan.HistoryFrom, plan.HistoryTo, cancellationToken);
        var series = plan.Series(totals, calendar);
        if (series.From is null)
        {
            // No finished working day has orders yet: no forecaster, the fake included, has anything to start from.
            return new ForecastRun(ForecastErrors.NotEnoughHistory(0, SeasonalNaiveForecaster.Period), series);
        }

        var modelStarted = clock.GetTimestamp();
        var (used, steps, fallbackReason) = Forecast(series.Values, plan.Steps(series, calendar));
        var modelTime = clock.ElapsedSince(modelStarted);

        if (steps.IsFailure)
        {
            return new ForecastRun(steps.Error, series, used, fallbackReason, modelTime);
        }

        var dishes = await ReadDishesAsync(plan, cancellationToken);
        var targetDays = GetDemandForecastDayResponse.ForTargets(plan, steps.Value, dishes);
        var response = GetDemandForecastResponse.From(used, clock.UtcNow, series, targetDays, dishes);
        return new ForecastRun(response, series, used, fallbackReason, modelTime);
    }

    /// <summary>The per-dish part (D45): weights from the history's menus, the target days' published menus, the dishes.</summary>
    private async Task<ForecastDishes> ReadDishesAsync(ForecastPlan plan, CancellationToken cancellationToken)
    {
        var history = await dishSource.GetMenuDishesAsync(plan.HistoryFrom, plan.HistoryTo, cancellationToken);
        var targetMenus = await dishSource.GetMenuDishesAsync(plan.Targets[0], plan.Targets[^1], cancellationToken);
        var dishes = await dishSource.GetDishesAsync(cancellationToken);
        return new ForecastDishes(DishShares.From(history), targetMenus, dishes);
    }

    /// <summary>The configured forecaster, or the baseline when it cannot answer; the first failure is the fallback reason.</summary>
    private (IDemandForecaster Used, Result<StepForecast[]> Steps, string? FallbackReason) Forecast(int[] history, int steps)
    {
        var primary = forecaster.Forecast(history, steps);
        if (primary.IsSuccess || forecaster is SeasonalNaiveForecaster)
        {
            return (forecaster, primary, null);
        }

        return (baseline, baseline.Forecast(history, steps), primary.Error.Code);
    }

    private ForecastLogEntry LogEntry(int days, ForecastRun run, TimeSpan total) => new(
        Guid.CreateVersion7(),
        clock.UtcNow,
        days,
        run.Series?.From,
        run.Series?.To,
        run.Series?.Values.Length ?? 0,
        aiOptions.Value.Provider.ToString(),
        run.Used?.Name,
        run.Used?.Mode,
        run.FallbackReason,
        run.Result.IsSuccess ? "ok" : run.Result.Error.Code,
        total.TotalMilliseconds,
        run.ModelTime.TotalMilliseconds,
        run.Result.IsSuccess ? string.Join(',', run.Result.Value.Days.Select(day => day.Portions)) : null,
        host.Label,
        host.Os,
        host.Architecture,
        host.Cpu,
        host.Cores,
        host.MemoryMb,
        host.Runtime);

    /// <summary>What one request did, for the response and the log; everything after the result is empty when the request was refused early.</summary>
    private sealed record ForecastRun(
        Result<GetDemandForecastResponse> Result,
        DemandSeries? Series = null,
        IDemandForecaster? Used = null,
        string? FallbackReason = null,
        TimeSpan ModelTime = default);
}
