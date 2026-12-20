using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Audit.Shared;
using CampusCanteen.Domain.Audit;
using CampusCanteen.Domain.Common;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Features.Audit.GetAuditLog;

/// <summary>
/// The audit log for the administrator (R45): one page of the staff actions of a period of canteen-local days, newest
/// first. The period is checked first, then the page; an empty period is an empty page, never a 404. Only reads.
/// </summary>
public sealed class GetAuditLogHandler(IAuditLogReader log, CanteenClock clock, IOptions<CanteenOptions> options)
    : IQueryHandler<GetAuditLogQuery, GetAuditLogResponse>
{
    private readonly int _pageSize = options.Value.AuditLogPageSize;

    public async Task<Result<GetAuditLogResponse>> HandleAsync(GetAuditLogQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var period = AuditPeriod.Check(query.From, query.To, clock);
        if (period.IsFailure)
        {
            return period.Error;
        }

        if (query.Page < 1)
        {
            return AuditErrors.InvalidPage;
        }

        var page = await log.GetPageAsync(
            period.Value.FromUtc, period.Value.ToUtc, (query.Page - 1) * _pageSize, _pageSize, cancellationToken);
        return GetAuditLogResponse.FromPage(period.Value, page, query.Page, _pageSize);
    }
}
