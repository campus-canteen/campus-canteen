namespace CampusCanteen.Forecasting;

/// <summary>
/// The read side of the forecast log (README §10.8, D37): the rows <see cref="IForecastLog"/> wrote, for the
/// administrator's CSV download (<c>GetForecastLog</c>). Read-only, untracked; it never writes.
/// </summary>
public interface IForecastLogReader
{
    /// <summary>
    /// Every row written from <paramref name="fromUtc"/> (inclusive) to <paramref name="toUtc"/> (exclusive), ordered by
    /// <see cref="ForecastLogEntry.AtUtc"/>, then by id. An empty list when there is none.
    /// </summary>
    Task<IReadOnlyList<ForecastLogEntry>> ListAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default);
}
