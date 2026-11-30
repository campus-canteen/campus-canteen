using CampusCanteen.Forecasting;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>
/// <see cref="IForecastLogReader"/> over the rows a test gives it, honouring the interface's contract: the UTC range
/// with its end left out, oldest first. Records the range it was asked for in <see cref="LastRange"/>.
/// </summary>
public sealed class FakeForecastLogReader(params ForecastLogEntry[] entries) : IForecastLogReader
{
    public (DateTime FromUtc, DateTime ToUtc)? LastRange { get; private set; }

    public Task<IReadOnlyList<ForecastLogEntry>> ListAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default)
    {
        LastRange = (fromUtc, toUtc);
        IReadOnlyList<ForecastLogEntry> rows =
        [
            .. entries
                .Where(entry => entry.AtUtc >= fromUtc && entry.AtUtc < toUtc)
                .OrderBy(entry => entry.AtUtc)
                .ThenBy(entry => entry.Id),
        ];
        return Task.FromResult(rows);
    }
}
