using CampusCanteen.Forecasting;

namespace CampusCanteen.Api.Features.Forecast.GetDemandForecast;

/// <summary>
/// The forecast (README §10.5): which forecaster answered, the history it read, and one row per target working day.
/// Portions and bounds are rounded up, never below 0, and the upper bound is never under the portions.
/// </summary>
public sealed record GetDemandForecastResponse(
    string Mode,
    string Model,
    DateTime GeneratedAtUtc,
    DateOnly HistoryFrom,
    DateOnly HistoryTo,
    int HistoryDays,
    IReadOnlyList<GetDemandForecastDayResponse> Days,
    string Note)
{
    public const string SuggestionNote = "Suggestion only. Stock is never changed automatically.";

    /// <param name="steps">The forecaster's steps after the history; the last <c>plan.Targets.Count</c> are the targets.</param>
    public static GetDemandForecastResponse From(
        IDemandForecaster forecaster, DateTime generatedAtUtc, ForecastPlan plan, DemandSeries series, IReadOnlyList<StepForecast> steps)
    {
        ArgumentNullException.ThrowIfNull(forecaster);
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(series);
        ArgumentNullException.ThrowIfNull(steps);

        var days = steps.Skip(steps.Count - plan.Targets.Count)
            .Zip(plan.Targets, (step, date) => GetDemandForecastDayResponse.From(date, step))
            .ToArray();
        return new(forecaster.Mode, forecaster.Name, generatedAtUtc, series.From!.Value, series.To!.Value, series.Values.Length, days, SuggestionNote);
    }
}

public sealed record GetDemandForecastDayResponse(DateOnly Date, int Portions, int Lower, int Upper)
{
    public static GetDemandForecastDayResponse From(DateOnly date, StepForecast step)
    {
        ArgumentNullException.ThrowIfNull(step);

        var portions = Up(step.Portions);
        return new(date, portions, Math.Min(Up(step.Lower), portions), Math.Max(Up(step.Upper), portions));
    }

    private static int Up(float value) => Math.Max(0, (int)Math.Ceiling(value));
}
