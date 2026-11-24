using System.Diagnostics.CodeAnalysis;
using System.Globalization;

using CampusCanteen.Domain.Common;

using Microsoft.ML;
using Microsoft.ML.Transforms.TimeSeries;

namespace CampusCanteen.Forecasting;

/// <summary>
/// The AI module's model (README §10.4): ML.NET's Singular Spectrum Analysis, <c>ForecastBySsa</c>, fitted on the
/// current daily series <b>inside every call</b> (D36), so a forecast always starts from the latest finished working day
/// and there is no model file to go stale. Its default parameters from Spike A (D35) are a window of 10 working days
/// (two weeks; 5 forecast a flat line), a buffer of 60, the whole history as the training size, and a 95 % interval.
/// </summary>
public sealed class SsaDemandForecaster : IDemandForecaster
{
    private readonly SsaOptions _options;
    private readonly Func<SsaOptions, IReadOnlyList<int>, int, SsaPrediction> _fit;

    public SsaDemandForecaster(SsaOptions? options = null)
        : this(options ?? new SsaOptions(), FitAndPredict)
    {
    }

    /// <summary>For tests: replaces the ML.NET call, so the one failure x64 machines cannot produce can be tested.</summary>
    internal SsaDemandForecaster(Func<IReadOnlyList<int>, int, SsaPrediction> fit)
    {
        ArgumentNullException.ThrowIfNull(fit);
        _options = new SsaOptions();
        _fit = (_, history, steps) => fit(history, steps);
    }

    internal SsaDemandForecaster(
        SsaOptions options,
        Func<SsaOptions, IReadOnlyList<int>, int, SsaPrediction> fit)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(fit);
        _options = options;
        _fit = fit;
    }

    public string Name =>
        $"ssa-w{_options.WindowSize}-s{_options.SeriesLength}-r{_options.Rank?.ToString(CultureInfo.InvariantCulture) ?? "auto"}";

    public string Mode => "ml";

    public Result<StepForecast[]> Forecast(IReadOnlyList<int> history, int steps)
    {
        ArgumentNullException.ThrowIfNull(history);

        // D35: ML.NET checks the trainSize parameter, not the rows it gets: with too few real days it "trains" and
        // forecasts zeros. Count the real series here, before ML.NET runs, and let the handler fall back.
        if (history.Count < _options.MinimumHistory)
        {
            return ForecastErrors.NotEnoughHistory(history.Count, _options.MinimumHistory);
        }

        try
        {
            var prediction = _fit(_options, history, steps);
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
    private static SsaPrediction FitAndPredict(SsaOptions options, IReadOnlyList<int> history, int steps)
    {
        var ml = new MLContext(seed: 0);
        var data = ml.Data.LoadFromEnumerable(history.Select(value => new SeriesPoint { Portions = value }));
        var model = ml.Forecasting.ForecastBySsa(
                outputColumnName: nameof(SsaPrediction.Portions),
                inputColumnName: nameof(SeriesPoint.Portions),
                windowSize: options.WindowSize,
                seriesLength: options.SeriesLength,
                trainSize: history.Count,
                horizon: steps,
                confidenceLevel: options.ConfidenceLevel,
                confidenceLowerBoundColumn: nameof(SsaPrediction.Lower),
                confidenceUpperBoundColumn: nameof(SsaPrediction.Upper),

                // ML.NET ignores `rank` unless the selection method is Fixed: with its default (Exact) every rank
                // forecast the same as the automatic one. Exact is that default, so the automatic rank is unchanged.
                rankSelectionMethod: options.Rank is null ? RankSelectionMethod.Exact : RankSelectionMethod.Fixed,
                rank: options.Rank)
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
