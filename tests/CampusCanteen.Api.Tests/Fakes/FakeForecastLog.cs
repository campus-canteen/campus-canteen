using CampusCanteen.Forecasting;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>Keeps every entry written, so a test can check the forecast log row (D37).</summary>
public sealed class FakeForecastLog : IForecastLog
{
    private readonly List<ForecastLogEntry> _entries = [];

    public IReadOnlyList<ForecastLogEntry> Entries => _entries;

    public Task WriteAsync(ForecastLogEntry entry, CancellationToken cancellationToken = default)
    {
        _entries.Add(entry);
        return Task.CompletedTask;
    }
}
