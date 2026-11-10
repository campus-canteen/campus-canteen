using CampusCanteen.Domain.Common;

namespace CampusCanteen.Forecasting;

/// <summary>One forecast step: the portions and the interval around them (README §10.5).</summary>
public sealed record StepForecast(float Portions, float Lower, float Upper);

/// <summary>
/// The AI module's port (README §8.3): the next <c>steps</c> working days from a history of working-day values. The
/// implementation is picked by <c>Ai:Provider</c>; a forecaster that cannot answer returns a <see cref="ForecastErrors"/>
/// failure, and the handler falls back to the baseline.
/// </summary>
public interface IDemandForecaster
{
    /// <summary>The forecaster's name in the response and the log, e.g. <c>seasonal-naive</c>.</summary>
    string Name { get; }

    /// <summary>The response's <c>mode</c>: <c>ml</c>, <c>baseline</c> or <c>fake</c>.</summary>
    string Mode { get; }

    Result<StepForecast[]> Forecast(IReadOnlyList<int> history, int steps);
}
