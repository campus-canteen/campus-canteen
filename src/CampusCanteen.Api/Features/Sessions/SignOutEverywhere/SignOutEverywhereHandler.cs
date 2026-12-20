using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Common;

namespace CampusCanteen.Api.Features.Sessions.SignOutEverywhere;

/// <summary>
/// <i>Sign out everywhere</i> (UC-44, R44): every session of the signed-in account ends, the one asking included; the
/// endpoint then clears this session's cookie, and every other device is signed out at its next request.
/// </summary>
public sealed class SignOutEverywhereHandler(IAccountSessionRepository sessions, IUnitOfWork unitOfWork)
    : ICommandHandler<SignOutEverywhereCommand>
{
    public async Task<Result> HandleAsync(SignOutEverywhereCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        await sessions.RemoveForAccountAsync(command.AccountId, keep: null, cancellationToken);
        return await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
