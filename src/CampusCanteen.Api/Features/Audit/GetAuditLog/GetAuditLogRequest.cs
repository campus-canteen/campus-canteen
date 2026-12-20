namespace CampusCanteen.Api.Features.Audit.GetAuditLog;

/// <summary>The <c>from</c>, <c>to</c> (<c>yyyy-MM-dd</c>) and optional <c>page</c> from the query string.</summary>
public sealed record GetAuditLogRequest(DateOnly? From, DateOnly? To, int? Page)
{
    public GetAuditLogQuery ToQuery() => new(From, To, Page ?? 1);
}
