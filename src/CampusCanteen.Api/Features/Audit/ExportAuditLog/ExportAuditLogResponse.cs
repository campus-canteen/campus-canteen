using System.Globalization;

using CampusCanteen.Api.Features.Audit.Shared;
using CampusCanteen.Domain.Audit;

namespace CampusCanteen.Api.Features.Audit.ExportAuditLog;

/// <summary>
/// The audit log as a CSV file: one row per action, newest first, the columns of route 67's entries flattened. Times
/// are UTC (<c>yyyy-MM-ddTHH:mm:ss.fffZ</c>), amounts in the invariant culture with two decimals, the action and the
/// role by name, a missing value empty.
/// </summary>
public sealed record ExportAuditLogResponse(string FileName, string Csv)
{
    public static readonly IReadOnlyList<string> Header =
    [
        "Id", "AtUtc", "Action", "ActorId", "ActorName", "ActorEmail", "TargetId", "TargetLabel", "TargetEmail",
        "Amount", "PreviousAmount", "Role", "IsActive",
    ];

    /// <summary>The file's bytes: UTF-8 with a byte-order mark.</summary>
    public byte[] ToBytes() => Common.Csv.ToUtf8WithBom(Csv);

    public static ExportAuditLogResponse From(AuditPeriod period, IReadOnlyList<AuditRow> rows)
    {
        ArgumentNullException.ThrowIfNull(period);
        ArgumentNullException.ThrowIfNull(rows);

        return new ExportAuditLogResponse(
            $"campuscanteen-audit-log-{Date(period.From)}-{Date(period.To)}.csv",
            Common.Csv.Write(Header, rows.Select(Row)));
    }

    private static string[] Row(AuditRow row) =>
    [
        row.Id.ToString(), row.AtUtc.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture),
        row.Action.ToString(), row.Actor.Id.ToString(), row.Actor.Name ?? string.Empty, row.Actor.Email ?? string.Empty,
        row.Target.Id?.ToString() ?? string.Empty, row.Target.Label ?? string.Empty, row.Target.Email ?? string.Empty,
        Money(row.Values.Amount), Money(row.Values.PreviousAmount), row.Values.Role?.ToString() ?? string.Empty,
        row.Values.IsActive switch { true => "true", false => "false", null => string.Empty },
    ];

    private static string Date(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string Money(decimal? amount) => amount?.ToString("0.00", CultureInfo.InvariantCulture) ?? string.Empty;
}
