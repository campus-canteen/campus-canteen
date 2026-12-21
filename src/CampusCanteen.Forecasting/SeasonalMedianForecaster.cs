using CampusCanteen.Domain.Common;

namespace CampusCanteen.Forecasting;

/// <summary>
/// "The same weekday over the last few weeks" (D73): step <i>k</i> is the median of the same working day in each of the
/// last <see cref="Weeks"/> finished weeks of the history, so one week out of line (an exam dip, a holiday week) does not
/// move the forecast the way it moves "the same weekday last week". Its interval is the lowest and the highest of those
/// values. With fewer weeks of history it takes the weeks there are; less than one week is <c>NotEnoughHistory</c>.
/// </summary>
public sealed class SeasonalMedianForecaster : IDemandForecaster
{
    /// <summary>
    /// How many weeks the median looks back by default: the API's candidate and Evaluate's (D73). Five, the best median of
    /// §10.6 run 3 on both SYNTHETIC seeds.
    /// </summary>
    public const int DefaultWeeks = 5;

    public SeasonalMedianForecaster(int weeks = DefaultWeeks)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(weeks, 1);
        Weeks = weeks;
    }

    public int Weeks { get; }

    public string Name => $"seasonal-median-{Weeks}";

    public string Mode => "seasonal";

    public Result<StepForecast[]> Forecast(IReadOnlyList<int> history, int steps)
    {
        ArgumentNullException.ThrowIfNull(history);

        if (history.Count < SeasonalNaiveForecaster.Period)
        {
            return ForecastErrors.NotEnoughHistory(history.Count, SeasonalNaiveForecaster.Period);
        }

        var weeks = Math.Min(Weeks, history.Count / SeasonalNaiveForecaster.Period);
        return Enumerable.Range(0, steps)
            .Select(step => Step(history, weeks, step % SeasonalNaiveForecaster.Period))
            .ToArray();
    }

    /// <summary>The same weekday in each of the last <paramref name="weeks"/> weeks: their median, lowest and highest.</summary>
    private static StepForecast Step(IReadOnlyList<int> history, int weeks, int weekday)
    {
        var lastWeek = history.Count - SeasonalNaiveForecaster.Period;
        var values = Enumerable.Range(0, weeks)
            .Select(back => history[lastWeek - (back * SeasonalNaiveForecaster.Period) + weekday])
            .Order()
            .ToArray();
        var middle = values.Length / 2;
        var median = values.Length % 2 == 1 ? values[middle] : (values[middle - 1] + values[middle]) / 2f;
        return new StepForecast(median, values[0], values[^1]);
    }
}
