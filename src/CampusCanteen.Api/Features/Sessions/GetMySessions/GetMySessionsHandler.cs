using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Common;

namespace CampusCanteen.Api.Features.Sessions.GetMySessions;

/// <summary>
/// The signed-in account's open sessions (UC-44, R44): an expired one is left out (it has ended, though its row stays
/// until the account's next sign-in). Every role; never fails.
/// </summary>
public sealed class GetMySessionsHandler(IAccountSessionRepository sessions, CanteenClock clock)
    : IQueryHandler<GetMySessionsQuery, GetMySessionsResponse>
{
    public async Task<Result<GetMySessionsResponse>> HandleAsync(GetMySessionsQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var nowUtc = clock.UtcNow;
        var all = await sessions.GetForAccountAsync(query.AccountId, cancellationToken);
        return GetMySessionsResponse.From(all.Where(session => !session.IsExpired(nowUtc)), query.CurrentSessionId);
    }
}
