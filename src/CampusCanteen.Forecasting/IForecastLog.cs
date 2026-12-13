namespace CampusCanteen.Forecasting;

/// <summary>
/// Where forecast requests are written (Infrastructure: the <c>ForecastLogs</c> table). It is telemetry, not business
/// state: it saves on its own, outside the unit of work, and a failed write never fails the forecast (D37).
/// </summary>
public interface IForecastLog
{
    Task WriteAsync(ForecastLogEntry entry, CancellationToken cancellationToken = default);
}
