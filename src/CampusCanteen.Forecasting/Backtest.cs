using CampusCanteen.Domain.Common;

namespace CampusCanteen.Forecasting;

public sealed record BacktestPeriod(DateOnly From, DateOnly To);

public sealed record Prediction(DateOnly Date, int Actual, int Forecast)
{
    public int Error => Math.Abs(Forecast - Actual);
}

public sealed record BacktestFailure(DateOnly Period, Error Error);

public sealed record BacktestResult(
    string Forecaster,
    IReadOnlyList<Prediction> Predictions,
    IReadOnlyList<BacktestFailure> Failures)
{
    public double Mae => Predictions.Count == 0 ? double.NaN : Predictions.Average(prediction => prediction.Error);

    public double Mape => Predictions
        .Where(prediction => prediction.Actual > 0)
        .Select(prediction => 100.0 * prediction.Error / prediction.Actual)
        .DefaultIfEmpty(0)
        .Average();
}

/// <summary>
/// Runs rolling-origin forecasts over shared periods. A period's forecast is made from the working days before its
/// first target day; periods can be calendar weeks for Evaluate or individual days for forecast accuracy.
/// </summary>
public static class Backtest
{
    public static BacktestResult Run(
        IReadOnlyList<DateOnly> dates,
        int[] values,
        int weeks,
        IDemandForecaster forecaster)
    {
        var periods = dates.Select(WeekOf).Distinct().TakeLast(weeks)
            .Select(week => new BacktestPeriod(week, week.AddDays(6)))
            .ToArray();
        return Run(dates, values, periods, forecaster);
    }

    public static BacktestResult Run(
        IReadOnlyList<DateOnly> dates,
        int[] values,
        IReadOnlyList<BacktestPeriod> periods,
        IDemandForecaster forecaster)
    {
        var predictions = new List<Prediction>();
        var failures = new List<BacktestFailure>();
        foreach (var period in periods)
        {
            var targets = dates.Select((date, index) => (date, index))
                .Where(target => target.date >= period.From && target.date <= period.To)
                .ToArray();
            if (targets.Length == 0)
            {
                continue;
            }

            var forecast = forecaster.Forecast(values[..targets[0].index], targets.Length);
            if (forecast.IsFailure)
            {
                failures.Add(new BacktestFailure(period.From, forecast.Error));
                continue;
            }

            predictions.AddRange(targets.Select((target, step) =>
                new Prediction(target.date, values[target.index], Rounded(forecast.Value[step].Portions))));
        }

        return new BacktestResult(forecaster.Name, predictions, failures);
    }

    /// <summary>The Monday of <paramref name="date"/>'s week.</summary>
    public static DateOnly WeekOf(DateOnly date) => date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

    private static int Rounded(float portions) => Math.Max(0, (int)Math.Ceiling(portions));
}
