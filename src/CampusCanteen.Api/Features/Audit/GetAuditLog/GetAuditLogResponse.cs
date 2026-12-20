using CampusCanteen.Api.Features.Audit.Shared;
using CampusCanteen.Domain.Audit;

namespace CampusCanteen.Api.Features.Audit.GetAuditLog;

/// <summary>One page of the period's staff actions, newest first; <paramref name="TotalCount"/> counts the whole period.</summary>
public sealed record GetAuditLogResponse(
    DateOnly From,
    DateOnly To,
    IReadOnlyList<AuditEntryResponse> Entries,
    int Page,
    int PageSize,
    int TotalCount)
{
    public static GetAuditLogResponse FromPage(AuditPeriod period, AuditLogPage page, int pageNumber, int pageSize)
    {
        ArgumentNullException.ThrowIfNull(period);
        ArgumentNullException.ThrowIfNull(page);

        return new(period.From, period.To, page.Entries.Select(AuditEntryResponse.From).ToArray(), pageNumber, pageSize, page.TotalCount);
    }
}
