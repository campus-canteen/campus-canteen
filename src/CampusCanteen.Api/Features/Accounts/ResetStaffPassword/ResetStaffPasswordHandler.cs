using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Common;

namespace CampusCanteen.Api.Features.Accounts.ResetStaffPassword;

/// <summary>
/// The administrator gives a staff account a new password (R26, D58), within R18's reach: a student's or an
/// administrator's id is <c>Account.NotFound</c>, as an unknown id. The password is checked first (R15, a 400 whatever is
/// stored). The account gets a new security stamp and its sessions are removed (R44), so they end at their next request.
/// </summary>
public sealed class ResetStaffPasswordHandler(
    IAccountRepository accounts,
    IAccountSessionRepository sessions,
    IPasswordHasher hasher,
    IUnitOfWork unitOfWork)
    : ICommandHandler<ResetStaffPasswordCommand>
{
    public async Task<Result> HandleAsync(ResetStaffPasswordCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var valid = Account.CheckPassword(command.Password);
        if (valid.IsFailure)
        {
            return valid;
        }

        var account = await accounts.GetByIdAsync(command.Id, cancellationToken);
        if (account.IsFailure)
        {
            return account.Error;
        }

        // CheckPassword accepted it above, so it is not null.
        var reset = account.Value.ResetStaffPassword(hasher.Hash(command.Password!));
        if (reset.IsFailure)
        {
            return reset;
        }

        var updated = await accounts.UpdateAsync(account.Value, cancellationToken);
        if (updated.IsFailure)
        {
            return updated.Error;
        }

        await sessions.RemoveForAccountAsync(account.Value.Id, keep: null, cancellationToken);
        return await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
