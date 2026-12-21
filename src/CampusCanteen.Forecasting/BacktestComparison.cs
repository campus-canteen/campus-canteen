namespace CampusCanteen.Forecasting;

/// <summary>One forecaster's error in one week of a comparison: the mean absolute error, portions a day.</summary>
public sealed record ForecasterError(string Forecaster, double Mae);

/// <summary>One calendar week of a comparison (its Monday), the working days forecast, and each forecaster's error.</summary>
public sealed record ComparedWeek(DateOnly WeekOf, int Days, IReadOnlyList<ForecasterError> Errors);

/// <summary>
/// Weekly backtests of several forecasters side by side (D73): the forecasters that answered at least one week, in the
/// order given, and the weeks every one of them answered, oldest first. A forecaster that answered no week (ML.NET
/// unavailable, too little history for its window) is left out rather than emptying the comparison; a week one of the
/// others could not forecast is left out for all, so every error is over the same days.
/// </summary>
public sealed record BacktestComparison(IReadOnlyList<ForecasterError> Overall, IReadOnlyList<ComparedWeek> Weeks)
{
    public static BacktestComparison Of(IReadOnlyList<BacktestResult> results)
    {
        ArgumentNullException.ThrowIfNull(results);

        var answering = results.Where(result => result.Predictions.Count > 0).ToArray();
        var failed = answering.SelectMany(result => result.Failures.Select(failure => failure.Period)).ToHashSet();
        var weeks = answering.SelectMany(result => result.Predictions.Select(prediction => Backtest.WeekOf(prediction.Date)))
            .Distinct()
            .Where(week => !failed.Contains(week))
            .Order()
            .ToArray();
        if (weeks.Length == 0)
        {
            return new BacktestComparison([], []);
        }

        var kept = answering
            .Select(result => (result.Forecaster, Predictions: result.Predictions.Where(prediction => weeks.Contains(Backtest.WeekOf(prediction.Date))).ToArray()))
            .ToArray();
        var overall = kept.Select(model => new ForecasterError(model.Forecaster, Mae(model.Predictions))).ToArray();
        var compared = weeks.Select(week => Week(week, kept)).ToArray();
        return new BacktestComparison(overall, compared);
    }

    private static ComparedWeek Week(DateOnly week, (string Forecaster, Prediction[] Predictions)[] models)
    {
        var errors = models
            .Select(model => new ForecasterError(model.Forecaster, Mae(model.Predictions.Where(prediction => Backtest.WeekOf(prediction.Date) == week))))
            .ToArray();
        var days = models[0].Predictions.Count(prediction => Backtest.WeekOf(prediction.Date) == week);
        return new ComparedWeek(week, days, errors);
    }

    private static double Mae(IEnumerable<Prediction> predictions) => predictions.Average(prediction => prediction.Error);
}
