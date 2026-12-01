using CampusCanteen.Forecasting;

namespace CampusCanteen.Api.Features.Forecast.GetForecastAccuracy;

/// <summary>One-day-ahead MAE and MAPE for the answering forecaster and the seasonal-naive baseline.</summary>
public sealed record GetForecastAccuracyResponse(
    string Model,
    double ForecastMae,
    double ForecastMape,
    double BaselineMae,
    double BaselineMape,
    IReadOnlyList<GetForecastAccuracyDayResponse> Days)
{
    public static GetForecastAccuracyResponse From(BacktestResult forecast, BacktestResult baseline)
    {
        ArgumentNullException.ThrowIfNull(forecast);
        ArgumentNullException.ThrowIfNull(baseline);

        var baselineByDate = baseline.Predictions.ToDictionary(prediction => prediction.Date);
        var days = forecast.Predictions
            .Select(prediction => GetForecastAccuracyDayResponse.From(prediction, baselineByDate[prediction.Date]))
            .ToArray();
        return new(forecast.Forecaster, forecast.Mae, forecast.Mape, baseline.Mae, baseline.Mape, days);
    }
}

public sealed record GetForecastAccuracyDayResponse(DateOnly Date, int Ordered, int Forecast, int Baseline)
{
    public static GetForecastAccuracyDayResponse From(Prediction forecast, Prediction baseline) =>
        new(forecast.Date, forecast.Actual, forecast.Forecast, baseline.Forecast);
}
