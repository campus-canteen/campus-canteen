using CampusCanteen.Domain.Common;

namespace CampusCanteen.Forecasting;

/// <summary>
/// The brief's baseline, "the same weekday last week" (README §10.6): step <i>k</i> repeats the value of the same
/// working day in the last finished week of the history. It has no interval of its own (lower = upper = the point).
/// It is also the fallback whenever the configured forecaster cannot answer (§8.3).
/// </summary>
public sealed class SeasonalNaiveForecaster : IDemandForecaster
{
    /// <summary>The weekly period of a working-day series (README §10.3).</summary>
    public const int Period = 5;

    public string Name => "seasonal-naive";

    public string Mode => "baseline";

    public Result<StepForecast[]> Forecast(IReadOnlyList<int> history, int steps)
    {
        ArgumentNullException.ThrowIfNull(history);

        if (history.Count < Period)
        {
            return ForecastErrors.NotEnoughHistory(history.Count, Period);
        }

        var lastWeek = history.Count - Period;
        return Enumerable.Range(0, steps)
            .Select(step => (float)history[lastWeek + (step % Period)])
            .Select(value => new StepForecast(value, value, value))
            .ToArray();
    }
}
