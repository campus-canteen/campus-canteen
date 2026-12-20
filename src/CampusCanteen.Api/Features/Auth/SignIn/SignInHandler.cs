using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Common;

namespace CampusCanteen.Api.Features.Auth.SignIn;

/// <summary>
/// Checks an email and a password and starts a session of the account they belong to (R44, D78), returning the account
/// with its security stamp and session for the cookie (D42, D58); the endpoint issues the cookie. The account's expired
/// sessions are removed in the same save. An unknown email, an empty field and a wrong password all give the
/// same <c>Account.InvalidCredentials</c> (401), and so does a deactivated account (R18). An administrator also gives
/// the code of its authenticator app; with the right password and a missing or wrong code the answer is
/// <c>Account.CodeRequired</c> (401, R17), so the sign-in page knows to ask for it.
/// R30 (D62) comes first: while the email or the client address is locked every sign-in is
/// <c>Account.TooManySignIns</c> (429), the right password too, and nothing is checked or counted. Otherwise each of
/// the refusals above counts one wrong sign-in, and a success clears the email's count.
/// </summary>
public sealed class SignInHandler(
    IAccountRepository accounts,
    IPasswordHasher hasher,
    TotpCodes totp,
    ISignInThrottle throttle,
    IAccountSessionRepository sessions,
    IUnitOfWork unitOfWork,
    CanteenClock clock) : ICommandHandler<SignInCommand, SignedInAccount>
{
    public async Task<Result<SignedInAccount>> HandleAsync(SignInCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (throttle.LockedFor(command.Email, command.ClientAddress) is { } wait)
        {
            return AccountErrors.TooManySignIns(wait);
        }

        var account = await CheckAsync(command, cancellationToken);
        if (account.IsFailure)
        {
            throttle.Failed(command.Email, command.ClientAddress);
            return account.Error;
        }

        throttle.Clear(account.Value.Email);
        return await StartSessionAsync(account.Value, command.Device, cancellationToken);
    }

    private async Task<Result<SignedInAccount>> StartSessionAsync(Account account, string? device, CancellationToken cancellationToken)
    {
        var nowUtc = clock.UtcNow;

        // The account was read from the store, so its id is not empty and Start cannot refuse it.
        var session = AccountSession.Start(account.Id, device, nowUtc).Value;
        await sessions.RemoveExpiredAsync(account.Id, nowUtc, cancellationToken);
        await sessions.AddAsync(session, cancellationToken);

        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsSuccess ? SignedInAccount.From(account, session.Id) : saved.Error;
    }

    private async Task<Result<Account>> CheckAsync(SignInCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.Email) || string.IsNullOrEmpty(command.Password))
        {
            return AccountErrors.InvalidCredentials;
        }

        var account = await accounts.GetByEmailAsync(command.Email, cancellationToken);
        if (account.IsFailure || !account.Value.IsActive || !hasher.Verify(account.Value.PasswordHash, command.Password))
        {
            return AccountErrors.InvalidCredentials;
        }

        // By role, not by "has a secret": an administrator without one (a row older than R17) never matches a code.
        if (account.Value.Role == AccountRole.Administrator && !totp.Verify(account.Value.TotpSecret, command.Code))
        {
            return AccountErrors.CodeRequired;
        }

        return account.Value;
    }
}
