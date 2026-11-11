using System.Diagnostics.CodeAnalysis;

using CampusCanteen.Domain.Common;

using Microsoft.ML;
using Microsoft.ML.Transforms.TimeSeries;

namespace CampusCanteen.Forecasting;

/// <summary>
/// The AI module's model (README §10.4): ML.NET's Singular Spectrum Analysis, <c>ForecastBySsa</c>, fitted on the
/// current daily series <b>inside every call</b> (D36), so a forecast always starts from the latest finished working day
/// and there is no model file to go stale. Parameters from Spike A (D35): a window of 10 working days (two weeks; 5
/// forecast a flat line), a buffer of 60, the whole history as the training size, a 95 % interval.
/// </summary>
public sealed class SsaDemandForecaster : IDemandForecaster
{
    public const int WindowSize = 10;
    public const int SeriesLength = 60;
    public const float ConfidenceLevel = 0.95f;

    /// <summary>ML.NET refuses a training size of 2 × the window or less (D35).</summary>
    public const int MinimumHistory = (2 * WindowSize) + 1;

    private readonly Func<IReadOnlyList<int>, int, SsaPrediction> _fit;

    public SsaDemandForecaster()
        : this(FitAndPredict)
    {
    }

    /// <summary>For tests: replaces the ML.NET call, so the one failure x64 machines cannot produce can be tested.</summary>
    internal SsaDemandForecaster(Func<IReadOnlyList<int>, int, SsaPrediction> fit) => _fit = fit;

    public string Name => $"ssa-w{WindowSize}";

    public string Mode => "ml";

    public Result<StepForecast[]> Forecast(IReadOnlyList<int> history, int steps)
    {
        ArgumentNullException.ThrowIfNull(history);

        // D35: ML.NET checks the trainSize parameter, not the rows it gets: with too few real days it "trains" and
        // forecasts zeros. Count the real series here, before ML.NET runs, and let the handler fall back.
        if (history.Count < MinimumHistory)
        {
            return ForecastErrors.NotEnoughHistory(history.Count, MinimumHistory);
        }

        try
        {
            var prediction = _fit(history, steps);
            return Enumerable.Range(0, steps)
                .Select(step => new StepForecast(prediction.Portions[step], prediction.Lower[step], prediction.Upper[step]))
                .ToArray();
        }
        catch (Exception exception) when (exception is DllNotFoundException or EntryPointNotFoundException
            or TypeInitializationException or BadImageFormatException)
        {
            // The forecaster's only catch (the module's other one, HostInfo.CpuName, only reads the machine for the log):
            // ML.NET's native Intel MKL ships for x64 only (risk 12). On a machine where it cannot load, the handler
            // serves the baseline and logs this code as the fallback reason.
            return ForecastErrors.ModelUnavailable(exception.GetType().Name);
        }
    }

    /// <summary>
    /// Fits SSA on <paramref name="history"/> and forecasts <paramref name="steps"/> days. Nothing is kept: a new seeded
    /// <see cref="MLContext"/> (the forecaster is a singleton, and concurrent requests must not share one) and a new
    /// prediction engine per call, never fed new observations.
    /// </summary>
    private static SsaPrediction FitAndPredict(IReadOnlyList<int> history, int steps)
    {
        var ml = new MLContext(seed: 0);
        var data = ml.Data.LoadFromEnumerable(history.Select(value => new SeriesPoint { Portions = value }));
        var model = ml.Forecasting.ForecastBySsa(
                outputColumnName: nameof(SsaPrediction.Portions),
                inputColumnName: nameof(SeriesPoint.Portions),
                windowSize: WindowSize,
                seriesLength: SeriesLength,
                trainSize: history.Count,
                horizon: steps,
                confidenceLevel: ConfidenceLevel,
                confidenceLowerBoundColumn: nameof(SsaPrediction.Lower),
                confidenceUpperBoundColumn: nameof(SsaPrediction.Upper))
            .Fit(data);
        using var engine = model.CreateTimeSeriesEngine<SeriesPoint, SsaPrediction>(ml);
        return engine.Predict();
    }
}

/// <summary>One day of the series, as ML.NET reads it.</summary>
public sealed class SeriesPoint
{
    public float Portions { get; set; }
}

/// <summary>SSA's output columns: one value per forecast step, and the interval's bounds.</summary>
[SuppressMessage("Performance", "CA1819:Properties should not return arrays", Justification = "ML.NET maps vector columns to array properties.")]
public sealed class SsaPrediction
{
    public float[] Portions { get; set; } = [];

    public float[] Lower { get; set; } = [];

    public float[] Upper { get; set; } = [];
}
