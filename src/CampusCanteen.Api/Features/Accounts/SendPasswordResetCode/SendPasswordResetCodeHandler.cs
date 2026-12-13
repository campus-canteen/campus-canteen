using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Common;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Features.Accounts.SendPasswordResetCode;

/// <summary>
/// A student who forgot the password asks for a code (R25, D58). Only the email's shape is refused (400); every other
/// request succeeds the same way, so nothing says whether the email has an account. Only a <b>student</b> gets a
/// code, by R24's rules: a new code only once the wait since the last one is over (within it nothing is sent), emailed in
/// the student's stored language, else the one asked for (D57, D68), <b>before</b> the reset is saved. A code that could not be sent is not saved and the
/// answer is still a success (the email sender has logged why); a save that loses a race to the same student's other
/// request is a success too, since that request's code is the one kept. The time a real student's request takes longer
/// (a hash, an email) is accepted (R25).
/// </summary>
public sealed class SendPasswordResetCodeHandler(
    IAccountRepository accounts,
    IPendingPasswordResetRepository resets,
    IPasswordHasher hasher,
    IVerificationCodeGenerator codes,
    IEmailSender email,
    IUnitOfWork unitOfWork,
    CanteenClock clock,
    IOptions<StudentSignUpOptions> options)
    : ICommandHandler<SendPasswordResetCodeCommand>
{
    private readonly VerificationPolicy _policy = options.Value.ToPolicy();

    public async Task<Result> HandleAsync(SendPasswordResetCodeCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var valid = Account.CheckEmail(command.Email);
        if (valid.IsFailure)
        {
            return valid.Error;
        }

        // Only a student: a student is never deactivated (R18 reaches staff only), and staff passwords are the
        // administrator's to reset (route 40).
        var found = await accounts.GetByEmailAsync(command.Email!, cancellationToken);
        if (found.IsFailure || found.Value.Role != AccountRole.Student)
        {
            return Result.Success();
        }

        var account = found.Value;
        var existing = await resets.GetByAccountIdAsync(account.Id, cancellationToken);
        if (existing.IsSuccess)
        {
            await RenewAsync(account, existing.Value, account.EmailLanguage(command.Language), cancellationToken);
        }
        else
        {
            await StartAsync(account, account.EmailLanguage(command.Language), cancellationToken);
        }

        // Whatever happened above, the answer is the same (R25).
        return Result.Success();
    }

    private async Task StartAsync(Account account, string? language, CancellationToken cancellationToken)
    {
        var code = codes.Next();
        if ((await SendAsync(account.Email, code, language, cancellationToken)).IsFailure)
        {
            return;
        }

        var reset = PendingPasswordReset.Start(account.Id, hasher.Hash(code), clock.UtcNow, _policy);
        if ((await resets.AddAsync(reset, cancellationToken)).IsSuccess)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task RenewAsync(
        Account account, PendingPasswordReset reset, string? language, CancellationToken cancellationToken)
    {
        // The wait first, so a request inside it sends, hashes and changes nothing.
        var now = clock.UtcNow;
        if (reset.CanRenew(now, _policy).IsFailure)
        {
            return;
        }

        var code = codes.Next();
        if ((await SendAsync(account.Email, code, language, cancellationToken)).IsFailure)
        {
            return;
        }

        // CanRenew accepted this instant, so Renew cannot fail here.
        _ = reset.Renew(hasher.Hash(code), now, _policy);
        if ((await resets.UpdateAsync(reset, cancellationToken)).IsSuccess)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }

    private Task<Result> SendAsync(string recipient, string code, string? language, CancellationToken cancellationToken)
    {
        var minutes = (int)_policy.CodeLifetime.TotalMinutes;
        return email.SendAsync(PasswordResetCodeEmail.Create(recipient, code, minutes, language), cancellationToken);
    }
}
