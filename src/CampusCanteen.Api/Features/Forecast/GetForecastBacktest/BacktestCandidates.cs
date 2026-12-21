using CampusCanteen.Forecasting;

namespace CampusCanteen.Api.Features.Forecast.GetForecastBacktest;

/// <summary>
/// The forecasters compared with the served one and the baseline (D73): SSA with the configured settings and the
/// seasonal median. Built once at startup; a handler test gives its own, so no unit test runs ML.NET.
/// </summary>
public sealed record BacktestCandidates(IReadOnlyList<IDemandForecaster> Forecasters);
