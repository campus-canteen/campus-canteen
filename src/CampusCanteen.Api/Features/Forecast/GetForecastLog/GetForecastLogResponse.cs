using System.Globalization;

using CampusCanteen.Api.Common;
using CampusCanteen.Forecasting;

namespace CampusCanteen.Api.Features.Forecast.GetForecastLog;

/// <summary>
/// The forecast log as a CSV file: one column per <c>ForecastLogs</c> field, named as in the table, so the file reads
/// like the table the teacher asked for (README §10.8); one row per request, oldest first. Times are UTC
/// (<c>yyyy-MM-ddTHH:mm:ss.fffZ</c>), dates <c>yyyy-MM-dd</c>, numbers in the invariant culture.
/// </summary>
public sealed record GetForecastLogResponse(string FileName, string Csv)
{
    public static readonly IReadOnlyList<string> Header =
    [
        nameof(ForecastLogEntry.Id), nameof(ForecastLogEntry.AtUtc), nameof(ForecastLogEntry.Days),
        nameof(ForecastLogEntry.HistoryFrom), nameof(ForecastLogEntry.HistoryTo), nameof(ForecastLogEntry.HistoryDays),
        nameof(ForecastLogEntry.Provider), nameof(ForecastLogEntry.Model), nameof(ForecastLogEntry.Mode),
        nameof(ForecastLogEntry.FallbackReason), nameof(ForecastLogEntry.Outcome), nameof(ForecastLogEntry.TotalMs),
        nameof(ForecastLogEntry.ModelMs), nameof(ForecastLogEntry.Result), nameof(ForecastLogEntry.HostLabel),
        nameof(ForecastLogEntry.Os), nameof(ForecastLogEntry.Architecture), nameof(ForecastLogEntry.Cpu),
        nameof(ForecastLogEntry.Cores), nameof(ForecastLogEntry.MemoryMb), nameof(ForecastLogEntry.Runtime),
    ];

    /// <summary>The file's bytes: UTF-8 with a byte-order mark.</summary>
    public byte[] ToBytes() => Common.Csv.ToUtf8WithBom(Csv);

    public static GetForecastLogResponse From(DateOnly from, DateOnly to, IReadOnlyList<ForecastLogEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        return new GetForecastLogResponse(
            $"campuscanteen-forecast-log-{Date(from)}-{Date(to)}.csv",
            Common.Csv.Write(Header, entries.Select(Row)));
    }

    private static string[] Row(ForecastLogEntry entry) =>
    [
        entry.Id.ToString(), entry.AtUtc.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture),
        Number(entry.Days), Date(entry.HistoryFrom), Date(entry.HistoryTo), Number(entry.HistoryDays),
        entry.Provider, entry.Model ?? string.Empty, entry.Mode ?? string.Empty, entry.FallbackReason ?? string.Empty,
        entry.Outcome, Number(entry.TotalMs), Number(entry.ModelMs), entry.Result ?? string.Empty, entry.HostLabel,
        entry.Os, entry.Architecture, entry.Cpu, Number(entry.Cores), Number(entry.MemoryMb), entry.Runtime,
    ];

    private static string Date(DateOnly? date) =>
        date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty;

    private static string Number<T>(T value)
        where T : IFormattable => value.ToString(null, CultureInfo.InvariantCulture);
}
