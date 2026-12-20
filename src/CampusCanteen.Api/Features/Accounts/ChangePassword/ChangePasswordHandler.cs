using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Common;

namespace CampusCanteen.Api.Features.Accounts.ChangePassword;

/// <summary>
/// Any signed-in account changes its own password, giving the current one first (R26, D58). The new password is
/// checked first (R15, a 400 whatever is stored), then the current one (<c>Account.CurrentPasswordWrong</c>, 422). The
/// account gets a new security stamp and its other sessions are removed (R44), so they end at their next request; the
/// endpoint gives this session a cookie with the new stamp. An administrator's TOTP secret stays as it is. A wrong current password counts as a wrong
/// sign-in for the account's email (R30): while that email is locked the password is not even checked, and a right one clears the count.
/// </summary>
public sealed class ChangePasswordHandler(
    IAccountRepository accounts,
    IAccountSessionRepository sessions,
    IPasswordHasher hasher,
    IUnitOfWork unitOfWork,
    ISignInThrottle throttle) : ICommandHandler<ChangePasswordCommand, SignedInAccount>
{
    public async Task<Result<SignedInAccount>> HandleAsync(ChangePasswordCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var valid = Account.CheckPassword(command.NewPassword);
        if (valid.IsFailure)
        {
            return valid.Error;
        }

        // The session check has just read this account; it is gone only if deleted in between (404).
        var account = await accounts.GetByIdAsync(command.AccountId, cancellationToken);
        if (account.IsFailure)
        {
            return account.Error;
        }

        if (throttle.LockedFor(account.Value.Email) is { } wait)
        {
            return AccountErrors.TooManySignIns(wait);
        }

        if (string.IsNullOrEmpty(command.CurrentPassword) || !hasher.Verify(account.Value.PasswordHash, command.CurrentPassword))
        {
            throttle.Failed(account.Value.Email);
            return AccountErrors.CurrentPasswordWrong;
        }

        throttle.Clear(account.Value.Email);

        // CheckPassword accepted it above, so it is not null.
        account.Value.SetPassword(hasher.Hash(command.NewPassword!));

        var updated = await accounts.UpdateAsync(account.Value, cancellationToken);
        if (updated.IsFailure)
        {
            return updated.Error;
        }

        await sessions.RemoveForAccountAsync(account.Value.Id, keep: command.SessionId, cancellationToken);
        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsSuccess ? SignedInAccount.From(account.Value, command.SessionId) : saved.Error;
    }
}
