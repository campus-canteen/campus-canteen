using System.Globalization;

namespace CampusCanteen.Evaluate;

/// <summary>Prints the backtest: MAE (portions per day) by week, overall and by weekday, and which forecaster wins.</summary>
internal static class Report
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    public static void Print(IReadOnlyList<BacktestResult> results)
    {
        var header = string.Concat(results.Select(result => $"{result.Forecaster + " MAE",22}"));
        Console.WriteLine($"{"Week of",-12}{"days",5}{header}");
        foreach (var week in results[0].Predictions.Select(prediction => Backtest.WeekOf(prediction.Date)).Distinct())
        {
            var cells = string.Concat(results.Select(result => Cell(result.Predictions.Where(p => Backtest.WeekOf(p.Date) == week))));
            Console.WriteLine($"{week.ToString("yyyy-MM-dd", Invariant),-12}{results[0].Predictions.Count(p => Backtest.WeekOf(p.Date) == week),5}{cells}");
        }

        Console.WriteLine($"{"Overall",-12}{results[0].Predictions.Count,5}{string.Concat(results.Select(result => Cell(result.Predictions)))}");
        Console.WriteLine();
        Console.WriteLine($"{"By weekday",-17}{header}");
        foreach (var day in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
        {
            Console.WriteLine($"{day,-17}{string.Concat(results.Select(result => Cell(result.Predictions.Where(p => p.Date.DayOfWeek == day))))}");
        }

        foreach (var (week, code) in results.SelectMany(result => result.Failures.Select(failure => (failure.Week, $"{result.Forecaster}: {failure.Code}"))))
        {
            Console.WriteLine($"Week of {week.ToString("yyyy-MM-dd", Invariant)} not forecast by {code}");
        }

        Console.WriteLine();
        Console.WriteLine(Verdict(results));
    }

    private static string Cell(IEnumerable<Prediction> predictions)
    {
        var list = predictions.ToList();
        return list.Count == 0 ? $"{"-",22}" : $"{list.Average(prediction => prediction.Error).ToString("F1", Invariant),22}";
    }

    /// <summary>The brief's rule: a model that cannot beat the baseline does not belong in production (README §10.6).</summary>
    private static string Verdict(IReadOnlyList<BacktestResult> results)
    {
        var model = results[0];
        var baseline = results[^1];
        var line = $"{model.Forecaster} MAE {model.Mae.ToString("F1", Invariant)} vs {baseline.Forecaster} MAE {baseline.Mae.ToString("F1", Invariant)} portions/day: ";
        return model.Mae < baseline.Mae
            ? line + $"{model.Forecaster} beats the baseline, so it may be served (Ai:Provider = MlNet)."
            : line + $"{model.Forecaster} does not beat the baseline, so the API keeps serving the baseline (Ai:Provider = Baseline).";
    }
}
