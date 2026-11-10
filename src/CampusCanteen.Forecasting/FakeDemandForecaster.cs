using CampusCanteen.Domain.Common;

namespace CampusCanteen.Forecasting;

/// <summary>
/// A deterministic forecaster (the brief's "fake"), picked with <c>Ai:Provider = Fake</c>: step <i>k</i> (from 1) is
/// <c>100 + 10 × k</c> with an interval of ±10. It ignores the history and never fails, so endpoint tests and demos
/// do not depend on data or on ML.NET.
/// </summary>
public sealed class FakeDemandForecaster : IDemandForecaster
{
    public string Name => "fake";

    public string Mode => "fake";

    public Result<StepForecast[]> Forecast(IReadOnlyList<int> history, int steps) =>
        Enumerable.Range(1, steps)
            .Select(step => 100f + (10 * step))
            .Select(value => new StepForecast(value, value - 10, value + 10))
            .ToArray();
}
