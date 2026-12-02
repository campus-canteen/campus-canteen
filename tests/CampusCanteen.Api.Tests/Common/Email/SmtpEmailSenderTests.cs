using System.Net.Sockets;

using CampusCanteen.Api.Common.Email;

using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;

namespace CampusCanteen.Api.Tests.Common.Email;

/// <summary>
/// Which failures the SMTP adapter turns into <c>Email.SendFailed</c> (D55). Sending itself is tested against a real
/// SMTP server in the integration tests (<c>SendRegistrationCodeEndpointTests</c>).
/// </summary>
public sealed class SmtpEmailSenderTests
{
    [Theory]
    [MemberData(nameof(MailServerFailures))]
    public void Given_AFailureOfTheMailServer_When_Classifying_Then_ItIsOne(Exception exception)
    {
        var failure = SmtpEmailSender.IsMailServerFailure(exception);

        failure.Should().BeTrue();
    }

    [Theory]
    [MemberData(nameof(Bugs))]
    public void Given_AnyOtherException_When_Classifying_Then_ItIsNotOneAndPropagates(Exception exception)
    {
        var failure = SmtpEmailSender.IsMailServerFailure(exception);

        failure.Should().BeFalse();
    }

    public static TheoryData<Exception> MailServerFailures() =>
    [
        new SmtpCommandException(SmtpErrorCode.RecipientNotAccepted, SmtpStatusCode.MailboxUnavailable, "550 no such user"),
        new SmtpProtocolException("The server replied out of turn."),
        new AuthenticationException("535 5.7.8 Username and Password not accepted."),
        new SslHandshakeException("The certificate was refused."),
        new IOException("The connection was closed."),
        new SocketException((int)SocketError.ConnectionRefused),
        new TimeoutException("No answer."),
    ];

    public static TheoryData<Exception> Bugs() =>
    [
        new InvalidOperationException("A bug."),
        new ArgumentException("A bad argument."),
        new NotSupportedException("The server offers no sign-in."),
    ];
}
