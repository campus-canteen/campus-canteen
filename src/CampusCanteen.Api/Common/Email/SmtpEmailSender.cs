using System.Net.Sockets;

using CampusCanteen.Domain.Common;

using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;

using Microsoft.Extensions.Options;

using MimeKit;

namespace CampusCanteen.Api.Common.Email;

/// <summary>
/// Email through an SMTP server with MailKit (D55): connect with the configured security, sign in when a user name is
/// set, send, quit. The whole email has <c>Email:Smtp:TimeoutSeconds</c>, so a stuck server cannot hold a sign-up open.
/// Only the mail server's own failures become <c>Email.SendFailed</c> (503), logged with their kind and the server's
/// reply (<see cref="IsMailServerFailure"/>); any other exception is a bug and is not caught.
/// </summary>
public sealed partial class SmtpEmailSender(
    IOptions<EmailOptions> options, TimeProvider time, ILogger<SmtpEmailSender> logger) : IEmailSender
{
    public async Task<Result> SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        var settings = options.Value;
        var smtp = settings.Smtp;
        using var mime = MimeMessageFactory.Create(message, MailboxAddress.Parse(settings.From), time.GetUtcNow());
        var timeout = TimeSpan.FromSeconds(smtp.TimeoutSeconds);

        // Network time, not the canteen's clock: the deadline runs on the machine's timer whatever TimeProvider says.
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(timeout);
        using var client = new SmtpClient { Timeout = (int)timeout.TotalMilliseconds };
        // Which step failed tells a refused address or network (connect) from refused credentials (sign-in).
        var step = "connect";
        try
        {
            await client.ConnectAsync(smtp.Host, smtp.Port, ToSocketOptions(smtp.Security), deadline.Token);
            if (!string.IsNullOrEmpty(smtp.UserName))
            {
                step = "sign-in";
                await client.AuthenticateAsync(smtp.UserName, smtp.Password, deadline.Token);
            }

            step = "send";
            await client.SendAsync(mime, deadline.Token);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            // The deadline, not the caller: the server did not finish in time.
            LogSendFailed(logger, smtp.Host, smtp.Port, step, "Timeout", $"no answer within {smtp.TimeoutSeconds} s", exception);
            return EmailErrors.SendFailed;
        }
        catch (Exception exception) when (IsMailServerFailure(exception))
        {
            // The one place an exception becomes a Result: the mail server is outside the API, and its failure is expected.
            LogSendFailed(logger, smtp.Host, smtp.Port, step, exception.GetType().Name, ReplyOf(exception), exception);
            return EmailErrors.SendFailed;
        }

        await QuitAsync(client, deadline.Token);
        return Result.Success();
    }

    /// <summary>
    /// Whether <paramref name="exception"/> is the mail server's failure rather than a bug: a refused command, a broken
    /// protocol, refused credentials, a failed TLS handshake, a socket or stream failure, or a read or write timeout.
    /// </summary>
    public static bool IsMailServerFailure(Exception exception) =>
        exception is CommandException or ProtocolException or AuthenticationException or SslHandshakeException
            or IOException or SocketException or TimeoutException;

    // The email has gone; a server that drops the line before QUIT's answer changes nothing, and disposing closes it.
    private static async Task QuitAsync(SmtpClient client, CancellationToken cancellationToken)
    {
        try
        {
            await client.DisconnectAsync(quit: true, cancellationToken);
        }
        catch (Exception exception) when (IsMailServerFailure(exception) || exception is OperationCanceledException)
        {
            // Nothing to do: see above.
        }
    }

    private static SecureSocketOptions ToSocketOptions(SmtpSecurity security) => security switch
    {
        SmtpSecurity.SslOnConnect => SecureSocketOptions.SslOnConnect,
        SmtpSecurity.None => SecureSocketOptions.None,
        _ => SecureSocketOptions.StartTls,
    };

    // The server's own words when it answered (status and text), else what failed. Never the password or the code:
    // neither is in a reply.
    private static string ReplyOf(Exception exception) => exception is SmtpCommandException command
        ? $"{(int)command.StatusCode} {command.Message}"
        : exception.Message;

    [LoggerMessage(Level = LogLevel.Warning, Message = "An email could not be sent through SMTP {Host}:{Port} at {Step}: {Kind}, {Reply}.")]
    private static partial void LogSendFailed(ILogger logger, string host, int port, string step, string kind, string reply, Exception exception);
}
