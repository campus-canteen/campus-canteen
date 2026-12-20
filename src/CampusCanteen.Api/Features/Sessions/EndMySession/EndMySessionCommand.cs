namespace CampusCanteen.Api.Features.Sessions.EndMySession;

/// <summary><paramref name="AccountId"/> is the signed-in account, never a value in the request (D42).</summary>
public sealed record EndMySessionCommand(Guid AccountId, Guid SessionId);
