using System.Globalization;
using System.Net;

using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Common;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Features.Accounts.SendRegistrationCode;

/// <summary>
/// A student starts signing up (D53): the request as registering checks it (R15), a university email (R23), an email
/// with no account, then a pending registration and a 6-digit code sent to the email (R24). Asking again for the same
/// email sends a new code once the wait is over. The email is sent before anything is saved, so a code that could not be
/// sent never exists.
/// </summary>
public sealed class SendRegistrationCodeHandler(
    IAccountRepository accounts,
    IPendingRegistrationRepository registrations,
    IPasswordHasher hasher,
    IVerificationCodeGenerator codes,
    IEmailSender email,
    IUnitOfWork unitOfWork,
    CanteenClock clock,
    IOptions<StudentSignUpOptions> options)
    : ICommandHandler<SendRegistrationCodeCommand, SendRegistrationCodeResponse>
{
    private readonly StudentSignUpOptions _options = options.Value;
    private readonly VerificationPolicy _policy = options.Value.ToPolicy();

    public async Task<Result<SendRegistrationCodeResponse>> HandleAsync(
        SendRegistrationCodeCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        // The request first: a malformed one is a 400 whatever is stored, and a bad password is never hashed.
        var valid = Account.CanCreate(command.Email, command.Name, command.Password);
        if (valid.IsFailure)
        {
            return valid.Error;
        }

        var domain = Account.CheckStudentDomain(command.Email!, _options.StudentEmailDomains);
        if (domain.IsFailure)
        {
            return domain.Error;
        }

        if (await accounts.ExistsWithEmailAsync(command.Email!, cancellationToken))
        {
            return AccountErrors.EmailTaken;
        }

        var existing = await registrations.GetByEmailAsync(command.Email!, cancellationToken);
        return existing.IsSuccess
            ? await RenewAsync(existing.Value, command, cancellationToken)
            : await StartAsync(command, cancellationToken);
    }

    private async Task<Result<SendRegistrationCodeResponse>> StartAsync(
        SendRegistrationCodeCommand command, CancellationToken cancellationToken)
    {
        var code = codes.Next();
        var registration = PendingRegistration.Start(
            command.Email!, command.Name!, hasher.Hash(command.Password!), hasher.Hash(code), clock.UtcNow, _policy);

        var sent = await SendAsync(registration.Email, code, cancellationToken);
        if (sent.IsFailure)
        {
            return sent.Error;
        }

        var added = await registrations.AddAsync(registration, cancellationToken);
        return added.IsFailure ? added.Error : await SaveAsync(registration, cancellationToken);
    }

    private async Task<Result<SendRegistrationCodeResponse>> RenewAsync(
        PendingRegistration registration, SendRegistrationCodeCommand command, CancellationToken cancellationToken)
    {
        // The wait first, so a refused request hashes nothing and changes nothing.
        var now = clock.UtcNow;
        var can = registration.CanRenew(now, _policy);
        if (can.IsFailure)
        {
            return can.Error;
        }

        var code = codes.Next();
        var sent = await SendAsync(registration.Email, code, cancellationToken);
        if (sent.IsFailure)
        {
            return sent.Error;
        }

        // CanRenew accepted this instant, so Renew cannot fail here.
        _ = registration.Renew(command.Name!, hasher.Hash(command.Password!), hasher.Hash(code), now, _policy);
        var updated = await registrations.UpdateAsync(registration, cancellationToken);
        return updated.IsFailure ? updated.Error : await SaveAsync(registration, cancellationToken);
    }

    private Task<Result> SendAsync(string to, string code, CancellationToken cancellationToken)
    {
        var minutes = (int)_policy.CodeLifetime.TotalMinutes;
        var body = $"""
            Your CampusCanteen sign-up code is {code}.

            Type it on the sign-up page within {minutes} minutes.

            If you did not sign up, ignore this email: no account is made without the code.
            """;

        // The same words as HTML (D55): the code large, nothing else (no images, links or tracking), every value encoded.
        var html = $"""
            <!DOCTYPE html>
            <html lang="en">
            <body style="font-family: Arial, Helvetica, sans-serif; color: #1f2933;">
            <p>Your CampusCanteen sign-up code is</p>
            <p style="font-family: Consolas, 'Courier New', monospace; font-size: 32px; font-weight: bold; letter-spacing: 6px;">{WebUtility.HtmlEncode(code)}</p>
            <p>Type it on the sign-up page within {WebUtility.HtmlEncode(minutes.ToString(CultureInfo.InvariantCulture))} minutes.</p>
            <p>If you did not sign up, ignore this email: no account is made without the code.</p>
            </body>
            </html>
            """;
        return email.SendAsync(new EmailMessage(to, $"Your CampusCanteen code: {code}", body, html), cancellationToken);
    }

    private async Task<Result<SendRegistrationCodeResponse>> SaveAsync(
        PendingRegistration registration, CancellationToken cancellationToken)
    {
        var saved = await unitOfWork.SaveChangesAsync(cancellationToken);
        return saved.IsSuccess ? SendRegistrationCodeResponse.From(registration, _policy) : saved.Error;
    }
}
