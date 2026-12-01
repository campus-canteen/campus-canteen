using System.Globalization;

using CampusCanteen.Forecasting;

namespace CampusCanteen.Evaluate;

/// <summary>Prints the backtest: MAE (portions per day) by week, overall and by weekday, and which forecaster wins.</summary>
internal static class Report
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    public static void Print(IReadOnlyList<BacktestResult> results)
    {
        var weeks = CommonWeeks(results);
        var evaluations = results.Select(result => new Evaluation(result, PredictionsIn(result, weeks))).ToArray();
        var header = string.Concat(results.Select(result => $"{result.Forecaster + " MAE",22}"));
        Console.WriteLine($"{"Week of",-12}{"days",5}{header}");
        foreach (var week in weeks)
        {
            var cells = string.Concat(evaluations.Select(evaluation => Cell(evaluation.Predictions.Where(p => Backtest.WeekOf(p.Date) == week))));
            var days = evaluations[0].Predictions.Count(prediction => Backtest.WeekOf(prediction.Date) == week);
            Console.WriteLine($"{week.ToString("yyyy-MM-dd", Invariant),-12}{days,5}{cells}");
        }

        Console.WriteLine($"{"Overall",-12}{evaluations[0].Predictions.Length,5}{string.Concat(evaluations.Select(evaluation => Cell(evaluation.Predictions)))}");
        Console.WriteLine();
        Console.WriteLine($"{"By weekday",-17}{header}");
        foreach (var day in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
        {
            Console.WriteLine($"{day,-17}{string.Concat(evaluations.Select(evaluation => Cell(evaluation.Predictions.Where(p => p.Date.DayOfWeek == day))))}");
        }

        foreach (var (week, code) in results.SelectMany(result => result.Failures.Select(failure => (failure.Period, $"{result.Forecaster}: {failure.Error.Code}"))))
        {
            Console.WriteLine($"Week of {week.ToString("yyyy-MM-dd", Invariant)} not forecast by {code}");
        }

        Console.WriteLine();
        foreach (var model in evaluations[..^1])
        {
            Console.WriteLine(Verdict(model, evaluations[^1]));
        }
    }

    private static string Cell(IEnumerable<Prediction> predictions)
    {
        var list = predictions.ToList();
        return list.Count == 0 ? $"{"-",22}" : $"{list.Average(prediction => prediction.Error).ToString("F1", Invariant),22}";
    }

    private static DateOnly[] CommonWeeks(IReadOnlyList<BacktestResult> results) =>
        results.SelectMany(result => result.Predictions.Select(prediction => Backtest.WeekOf(prediction.Date))
                .Concat(result.Failures.Select(failure => failure.Period)))
            .Distinct()
            .OrderBy(week => week)
            .Where(week => results.All(result => result.Failures.All(failure => failure.Period != week)))
            .ToArray();

    private static Prediction[] PredictionsIn(BacktestResult result, IReadOnlyList<DateOnly> weeks) =>
        result.Predictions.Where(prediction => weeks.Contains(Backtest.WeekOf(prediction.Date))).ToArray();

    /// <summary>The brief's rule: a model that cannot beat the baseline does not belong in production (README §10.6).</summary>
    private static string Verdict(Evaluation model, Evaluation baseline)
    {
        var matchedBaseline = baseline.Predictions
            .Where(prediction => model.Predictions.Any(candidate => candidate.Date == prediction.Date))
            .ToArray();
        if (model.Predictions.Length == 0 || matchedBaseline.Length == 0)
        {
            return $"No comparable forecast days for {model.Result.Forecaster} and {baseline.Result.Forecaster}.";
        }

        var modelMae = model.Predictions.Average(prediction => prediction.Error);
        var baselineMae = matchedBaseline.Average(prediction => prediction.Error);
        var line = $"{model.Result.Forecaster} MAE {modelMae.ToString("F1", Invariant)} vs {baseline.Result.Forecaster} MAE {baselineMae.ToString("F1", Invariant)} portions/day: ";
        return modelMae < baselineMae
            ? line + $"{model.Result.Forecaster} beats the baseline, so it may be served (Ai:Provider = MlNet)."
            : line + $"{model.Result.Forecaster} does not beat the baseline, so the API keeps serving the baseline (Ai:Provider = Baseline).";
    }

    private sealed record Evaluation(BacktestResult Result, Prediction[] Predictions);
}
