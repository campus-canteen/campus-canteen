namespace CampusCanteen.Api.Features.Audit.GetAuditLog;

/// <summary>The canteen-local days to read, both included (<c>null</c> when missing), and the page, from 1.</summary>
public sealed record GetAuditLogQuery(DateOnly? From, DateOnly? To, int Page);
