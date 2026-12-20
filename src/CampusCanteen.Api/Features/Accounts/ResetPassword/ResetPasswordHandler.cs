using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Common;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Features.Accounts.ResetPassword;

/// <summary>
/// A student types the emailed code and a new password (R25, D58). The request first: the email's shape and the new
/// password by R15 (400, whatever is stored). Then an unknown email, an account that is not a student and an
/// account with no reset waiting all answer <c>Account.CodeWrong</c>, as a wrong code does, so the route reveals
/// nothing. The code follows R24's rules; a wrong one is counted and that count saved although the answer is a failure.
/// A right one sets the password (a new security stamp, R26, and every session of the account removed, R44) and removes the
/// reset, in one save. It does not sign in, but once saved it lifts the email's sign-in lock (R30, D62): the student
/// has just shown they read the email's inbox. The lock on a client address stays.
/// </summary>
public sealed class ResetPasswordHandler(
    IAccountRepository accounts,
    IPendingPasswordResetRepository resets,
    IAccountSessionRepository sessions,
    IPasswordHasher hasher,
    IUnitOfWork unitOfWork,
    CanteenClock clock,
    IOptions<StudentSignUpOptions> options,
    ISignInThrottle throttle)
    : ICommandHandler<ResetPasswordCommand>
{
    private readonly VerificationPolicy _policy = options.Value.ToPolicy();

    public async Task<Result> HandleAsync(ResetPasswordCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var valid = CheckRequest(command);
        if (valid.IsFailure)
        {
            return valid;
        }

        var found = await accounts.GetByEmailAsync(command.Email!, cancellationToken);
        if (found.IsFailure || found.Value.Role != AccountRole.Student)
        {
            return AccountErrors.CodeWrong;
        }

        var waiting = await resets.GetByAccountIdAsync(found.Value.Id, cancellationToken);
        if (waiting.IsFailure)
        {
            return waiting.Error;
        }

        var reset = waiting.Value;
        var verified = reset.Verify(TypedCode.Matches(hasher, reset.CodeHash, command.Code), clock.UtcNow, _policy);
        return verified.IsFailure
            ? await CountAttemptAsync(reset, verified.Error, cancellationToken)
            : await SetPasswordAsync(found.Value, reset, command.NewPassword!, cancellationToken);
    }

    private static Result CheckRequest(ResetPasswordCommand command)
    {
        var email = Account.CheckEmail(command.Email);
        return email.IsFailure ? email : Account.CheckPassword(command.NewPassword);
    }

    private async Task<Result> SetPasswordAsync(
        Account account, PendingPasswordReset reset, string newPassword, CancellationToken cancellationToken)
    {
        account.SetPassword(hasher.Hash(newPassword));
        var updated = await accounts.UpdateAsync(account, cancellationToken);
        if (updated.IsFailure)
        {
            return updated.Error;
        }

        var removed = await resets.RemoveAsync(reset, cancellationToken);
        if (removed.IsFailure)
        {
            return removed;
        }

        // R44: a new password ends every session of the account.
        await sessions.RemoveForAccountAsync(account.Id, keep: null, cancellationToken);

        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        if (saved.IsSuccess)
        {
            throttle.Clear(account.Email);
        }

        return saved;
    }

    /// <summary>Saves the attempt a wrong code counted (and nothing else changed for an expired or void one), then refuses.</summary>
    private async Task<Result> CountAttemptAsync(PendingPasswordReset reset, Error refusal, CancellationToken cancellationToken)
    {
        var updated = await resets.UpdateAsync(reset, cancellationToken);
        if (updated.IsFailure)
        {
            return updated.Error;
        }

        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsSuccess ? refusal : saved.Error;
    }
}
