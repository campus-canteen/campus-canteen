using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Common;

namespace CampusCanteen.Api.Features.Auth.SignOut;

/// <summary>
/// Ends the session the cookie belongs to (R44, D78): its row is removed, so a copy of the cookie is refused too. With
/// nobody signed in there is nothing to end and nothing is saved.
/// </summary>
public sealed class SignOutHandler(IAccountSessionRepository sessions, IUnitOfWork unitOfWork) : ICommandHandler<SignOutCommand>
{
    public async Task<Result> HandleAsync(SignOutCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (command.SessionId is not { } sessionId)
        {
            return Result.Success();
        }

        await sessions.RemoveAsync(sessionId, cancellationToken);
        return await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
