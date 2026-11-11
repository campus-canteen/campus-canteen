using CampusCanteen.Forecasting;

namespace CampusCanteen.Evaluate;

/// <summary>One forecast day of the backtest: what happened, and what the forecaster said the day before its week began.</summary>
internal sealed record Prediction(DateOnly Date, int Actual, int Forecast)
{
    public int Error => Math.Abs(Forecast - Actual);
}

/// <summary>A forecaster's backtest: every predicted day, and the weeks it could not forecast (with the error code).</summary>
internal sealed record BacktestResult(string Forecaster, IReadOnlyList<Prediction> Predictions, IReadOnlyList<(DateOnly Week, string Code)> Failures)
{
    public double Mae => Predictions.Count == 0 ? double.NaN : Predictions.Average(prediction => prediction.Error);
}

/// <summary>
/// The rolling-origin backtest of README §10.6: for each of the last <c>weeks</c> calendar weeks of the series, the
/// forecaster gets every working day before that week and forecasts the week's working days, as the API would have the
/// weekend before. Forecasts are rounded up and never below 0, exactly as the API answers (§10.5).
/// </summary>
internal static class Backtest
{
    public static BacktestResult Run(IReadOnlyList<DateOnly> dates, int[] values, int weeks, IDemandForecaster forecaster)
    {
        var predictions = new List<Prediction>();
        var failures = new List<(DateOnly Week, string Code)>();
        foreach (var week in dates.Select(WeekOf).Distinct().TakeLast(weeks))
        {
            var origin = IndexOfFirst(dates, week);
            var count = dates.Count(date => WeekOf(date) == week);
            var forecast = forecaster.Forecast(values[..origin], count);
            if (forecast.IsFailure)
            {
                failures.Add((week, forecast.Error.Code));
                continue;
            }

            predictions.AddRange(Enumerable.Range(0, count)
                .Select(step => new Prediction(dates[origin + step], values[origin + step], Rounded(forecast.Value[step].Portions))));
        }

        return new BacktestResult(forecaster.Name, predictions, failures);
    }

    /// <summary>The Monday of <paramref name="date"/>'s week.</summary>
    public static DateOnly WeekOf(DateOnly date) => date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

    private static int IndexOfFirst(IReadOnlyList<DateOnly> dates, DateOnly week)
    {
        var index = 0;
        while (WeekOf(dates[index]) != week)
        {
            index++;
        }

        return index;
    }

    private static int Rounded(float portions) => Math.Max(0, (int)Math.Ceiling(portions));
}
