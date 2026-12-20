namespace CampusCanteen.Api.Features.Audit.ExportAuditLog;

/// <summary>The <c>from</c> and <c>to</c> dates from the query string (<c>yyyy-MM-dd</c>, canteen-local days).</summary>
public sealed record ExportAuditLogRequest(DateOnly? From, DateOnly? To)
{
    public ExportAuditLogQuery ToQuery() => new(From, To);
}
