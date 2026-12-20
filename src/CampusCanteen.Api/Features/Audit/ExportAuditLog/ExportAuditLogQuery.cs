namespace CampusCanteen.Api.Features.Audit.ExportAuditLog;

/// <summary>The canteen-local days to export, both included; <c>null</c> when the query string had none.</summary>
public sealed record ExportAuditLogQuery(DateOnly? From, DateOnly? To);
