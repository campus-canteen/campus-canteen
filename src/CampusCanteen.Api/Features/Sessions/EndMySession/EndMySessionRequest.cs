namespace CampusCanteen.Api.Features.Sessions.EndMySession;

/// <summary>The session from the route, bound with <c>[AsParameters]</c>; the account is the signed-in one (D42).</summary>
public sealed record EndMySessionRequest(Guid Id)
{
    public EndMySessionCommand ToCommand(Guid accountId) => new(accountId, Id);
}
