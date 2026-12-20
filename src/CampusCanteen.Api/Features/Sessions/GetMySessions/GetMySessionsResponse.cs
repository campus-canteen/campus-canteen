using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.Features.Sessions.GetMySessions;

/// <summary>The account's open sessions, the one asking first, then the last seen first (R44).</summary>
public sealed record GetMySessionsResponse(IReadOnlyList<SessionResponse> Sessions)
{
    public static GetMySessionsResponse From(IEnumerable<AccountSession> sessions, Guid? currentSessionId) =>
        new(sessions
            .Select(session => SessionResponse.From(session, session.Id == currentSessionId))
            .OrderByDescending(session => session.Current)
            .ToList());
}

/// <param name="Device">The browser and system (<c>Edge · Windows</c>), <c>null</c> when they could not be told.</param>
/// <param name="Current">The session this request came from.</param>
public sealed record SessionResponse(Guid Id, string? Device, DateTime SignedInAtUtc, DateTime LastSeenAtUtc, bool Current)
{
    public static SessionResponse From(AccountSession session, bool current)
    {
        ArgumentNullException.ThrowIfNull(session);
        return new(session.Id, session.Device, session.SignedInAtUtc, session.LastSeenAtUtc, current);
    }
}
