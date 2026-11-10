namespace CampusCanteen.Forecasting;

/// <summary>
/// One forecast request, as the teacher's optional AI log asks (README §10.8, D37): the request, the forecaster
/// configured and the one that answered, the outcome, the times and the machine. Daily counts only, no personal data.
/// </summary>
public sealed record ForecastLogEntry(
    Guid Id,
    DateTime AtUtc,
    int Days,
    DateOnly? HistoryFrom,
    DateOnly? HistoryTo,
    int HistoryDays,
    string Provider,
    string? Model,
    string? Mode,
    string? FallbackReason,
    string Outcome,
    double TotalMs,
    double ModelMs,
    string? Result,
    string HostLabel,
    string Os,
    string Architecture,
    string Cpu,
    int Cores,
    long MemoryMb,
    string Runtime);

/// <summary>
/// Where forecast requests are written (Infrastructure: the <c>ForecastLogs</c> table). It is telemetry, not business
/// state: it saves on its own, outside the unit of work, and a failed write never fails the forecast (D37).
/// </summary>
public interface IForecastLog
{
    Task WriteAsync(ForecastLogEntry entry, CancellationToken cancellationToken = default);
}
