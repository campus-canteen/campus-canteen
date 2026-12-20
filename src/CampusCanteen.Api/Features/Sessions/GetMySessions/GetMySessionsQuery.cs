namespace CampusCanteen.Api.Features.Sessions.GetMySessions;

/// <summary>The signed-in account and the session asking, never values in the request (D42).</summary>
public sealed record GetMySessionsQuery(Guid AccountId, Guid? CurrentSessionId);
