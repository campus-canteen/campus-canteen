using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Common;

namespace CampusCanteen.Api.Features.Sessions.EndMySession;

/// <summary>
/// The signed-in account ends one of its sessions (UC-44, R44): its device is signed out at its next request. An
/// unknown session, one already ended or another account's is <c>Session.NotFound</c> (404), never 403. Ending the
/// session asking is allowed: it is then signed out at its own next request.
/// </summary>
public sealed class EndMySessionHandler(IAccountSessionRepository sessions, IUnitOfWork unitOfWork)
    : ICommandHandler<EndMySessionCommand>
{
    public async Task<Result> HandleAsync(EndMySessionCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var session = await sessions.GetByIdAsync(command.SessionId, cancellationToken);
        if (session.IsFailure || session.Value.AccountId != command.AccountId)
        {
            return SessionErrors.NotFound(command.SessionId);
        }

        await sessions.RemoveAsync(command.SessionId, cancellationToken);
        return await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
