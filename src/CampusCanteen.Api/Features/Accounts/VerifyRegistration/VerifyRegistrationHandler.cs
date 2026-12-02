using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Common;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Features.Accounts.VerifyRegistration;

/// <summary>
/// A student types the code from the email (R24, D53): a code that verifies makes the student account from the pending
/// registration and removes it, in one save. It does not sign in. A wrong code is counted, and that count is saved
/// although the answer is a failure. Anything typed as the code that is not the code is simply wrong, with no hint.
/// </summary>
public sealed class VerifyRegistrationHandler(
    IAccountRepository accounts,
    IPendingRegistrationRepository registrations,
    IPasswordHasher hasher,
    IUnitOfWork unitOfWork,
    CanteenClock clock,
    IOptions<StudentSignUpOptions> options)
    : ICommandHandler<VerifyRegistrationCommand, AccountResponse>
{
    private const int CodeLength = 6;

    private readonly VerificationPolicy _policy = options.Value.ToPolicy();

    public async Task<Result<AccountResponse>> HandleAsync(VerifyRegistrationCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (string.IsNullOrWhiteSpace(command.Email))
        {
            return AccountErrors.EmailRequired;
        }

        var found = await registrations.GetByEmailAsync(command.Email, cancellationToken);
        if (found.IsFailure)
        {
            return found.Error;
        }

        var registration = found.Value;

        // R15 before anything changes: an account made meanwhile for this email ends the sign-up.
        if (await accounts.ExistsWithEmailAsync(registration.Email, cancellationToken))
        {
            return await EndAsync(registration, AccountErrors.EmailTaken, cancellationToken);
        }

        var verified = registration.Verify(Matches(registration, command.Code), clock.UtcNow, _policy);
        if (verified.IsFailure)
        {
            return await CountAttemptAsync(registration, verified.Error, cancellationToken);
        }

        return await CreateAccountAsync(registration, cancellationToken);
    }

    private bool Matches(PendingRegistration registration, string? code)
    {
        var typed = code?.Trim();
        return typed is { Length: CodeLength } && typed.All(char.IsAsciiDigit) && hasher.Verify(registration.CodeHash, typed);
    }

    private async Task<Result<AccountResponse>> CreateAccountAsync(
        PendingRegistration registration, CancellationToken cancellationToken)
    {
        // The pending registration holds what CanCreate accepted when the code was asked for, so ToAccount cannot fail.
        var account = registration.ToAccount().Value;
        var added = await accounts.AddAsync(account, cancellationToken);
        if (added.IsFailure)
        {
            return added.Error;
        }

        var removed = await registrations.RemoveAsync(registration, cancellationToken);
        if (removed.IsFailure)
        {
            return removed.Error;
        }

        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsSuccess ? AccountResponse.From(account) : saved.Error;
    }

    /// <summary>Saves the attempt a wrong code counted (and nothing else changed for an expired or void one), then refuses.</summary>
    private async Task<Result<AccountResponse>> CountAttemptAsync(
        PendingRegistration registration, Error refusal, CancellationToken cancellationToken)
    {
        var updated = await registrations.UpdateAsync(registration, cancellationToken);
        if (updated.IsFailure)
        {
            return updated.Error;
        }

        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsSuccess ? refusal : saved.Error;
    }

    /// <summary>Removes a sign-up that can no longer become an account, then refuses.</summary>
    private async Task<Result<AccountResponse>> EndAsync(
        PendingRegistration registration, Error refusal, CancellationToken cancellationToken)
    {
        var removed = await registrations.RemoveAsync(registration, cancellationToken);
        if (removed.IsFailure)
        {
            return removed.Error;
        }

        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsSuccess ? refusal : saved.Error;
    }
}
