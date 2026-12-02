using System.Net;
using System.Net.Mail;

using CampusCanteen.Domain.Common;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Common.Email;

/// <summary>
/// Email through an SMTP server (D53), with .NET's own <see cref="SmtpClient"/>: one plain-text message at a time is all
/// the API sends, so no package is needed. A server that refuses or cannot be reached is <c>Email.SendFailed</c> (503),
/// logged with its reason.
/// </summary>
public sealed partial class SmtpEmailSender(IOptions<EmailOptions> options, ILogger<SmtpEmailSender> logger) : IEmailSender
{
    public async Task<Result> SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        var settings = options.Value;
        using var client = new SmtpClient(settings.Smtp.Host, settings.Smtp.Port) { EnableSsl = settings.Smtp.EnableSsl };
        if (!string.IsNullOrEmpty(settings.Smtp.UserName))
        {
            client.Credentials = new NetworkCredential(settings.Smtp.UserName, settings.Smtp.Password);
        }

        using var mail = new MailMessage(new MailAddress(settings.From), new MailAddress(message.To))
        {
            Subject = message.Subject,
            Body = message.Body,
            IsBodyHtml = false,
        };

        try
        {
            await client.SendMailAsync(mail, cancellationToken);
            return Result.Success();
        }
        catch (SmtpException exception)
        {
            // The one place an exception becomes a Result: the mail server is outside the API, and its failure is expected.
            LogSendFailed(logger, exception);
            return EmailErrors.SendFailed;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "An email could not be sent through SMTP.")]
    private static partial void LogSendFailed(ILogger logger, Exception exception);
}
