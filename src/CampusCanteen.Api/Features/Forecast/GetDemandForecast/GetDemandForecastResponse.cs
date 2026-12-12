using CampusCanteen.Forecasting;

namespace CampusCanteen.Api.Features.Forecast.GetDemandForecast;

/// <summary>
/// The forecast (README §10.5): which forecaster answered, the history it read, one row per target working day with its
/// menu's dishes when one is published, and every active dish's weight (D45). Portions and bounds are rounded up, never
/// below 0, and the upper bound is never under the portions.
/// </summary>
public sealed record GetDemandForecastResponse(
    string Mode,
    string Model,
    DateTime GeneratedAtUtc,
    DateOnly HistoryFrom,
    DateOnly HistoryTo,
    int HistoryDays,
    IReadOnlyList<GetDemandForecastDayResponse> Days,
    IReadOnlyList<GetDemandForecastDishWeightResponse> DishWeights,
    string Note)
{
    public const string SuggestionNote = "Suggestion only. Stock is never changed automatically.";

    /// <param name="days">The target days, from <see cref="GetDemandForecastDayResponse.ForTargets"/>.</param>
    public static GetDemandForecastResponse From(
        IDemandForecaster forecaster,
        DateTime generatedAtUtc,
        DemandSeries series,
        IReadOnlyList<GetDemandForecastDayResponse> days,
        ForecastDishes dishes)
    {
        ArgumentNullException.ThrowIfNull(forecaster);
        ArgumentNullException.ThrowIfNull(series);
        ArgumentNullException.ThrowIfNull(dishes);

        return new(
            forecaster.Mode, forecaster.Name, generatedAtUtc, series.From!.Value, series.To!.Value, series.Values.Length, days, dishes.Weights(), SuggestionNote);
    }
}

/// <summary>One target day; <see cref="Dishes"/> is empty while no menu is published for it.</summary>
public sealed record GetDemandForecastDayResponse(
    DateOnly Date, int Portions, int Lower, int Upper, IReadOnlyList<GetDemandForecastDishResponse> Dishes)
{
    /// <summary>One row per target day of the plan.</summary>
    /// <param name="steps">The forecaster's steps after the history; the last <c>plan.Targets.Count</c> are the targets.</param>
    public static GetDemandForecastDayResponse[] ForTargets(ForecastPlan plan, IReadOnlyList<StepForecast> steps, ForecastDishes dishes)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(steps);

        return steps.Skip(steps.Count - plan.Targets.Count)
            .Zip(plan.Targets, (step, date) => From(date, step, dishes))
            .ToArray();
    }

    public static GetDemandForecastDayResponse From(DateOnly date, StepForecast step, ForecastDishes dishes)
    {
        ArgumentNullException.ThrowIfNull(step);
        ArgumentNullException.ThrowIfNull(dishes);

        var portions = Up(step.Portions);
        var lower = Math.Min(Up(step.Lower), portions);
        var upper = Math.Max(Up(step.Upper), portions);
        return new(date, portions, lower, upper, dishes.ForDay(date, portions, lower, upper));
    }

    private static int Up(float value) => Math.Max(0, (int)Math.Ceiling(value));
}

/// <summary>A dish's part of its day (D45): the portions add up to the day's; each bound is its share of the day's bound, kept around its portions.</summary>
public sealed record GetDemandForecastDishResponse(Guid MenuItemId, string Name, int Portions, int Lower, int Upper);

/// <summary>An active dish's weight (1.0 = an average dish) and the history days with orders it rests on (0: never served, weight 1.0).</summary>
public sealed record GetDemandForecastDishWeightResponse(Guid MenuItemId, string Name, double Weight, int DaysServed);
