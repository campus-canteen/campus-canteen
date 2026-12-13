using CampusCanteen.Api.Common.Email;
using CampusCanteen.Domain.Common;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.IntegrationTests.Common.Email;

/// <summary>
/// <see cref="SmtpEmailSender"/> on its own (teacher's review MIN-01, step F7, D55), against <see cref="TestSmtpServer"/>:
/// a real SMTP conversation on localhost for each step that can fail (connect, sign-in, send, QUIT) and each security
/// setting. Which exceptions count as the server's failure is <c>Api.Tests</c>' <c>SmtpEmailSenderTests</c>.
/// </summary>
public sealed class SmtpEmailSenderTests
{
    private static readonly EmailMessage Message = new("ana@info.uaic.ro", "Your code 123456", "Your code is 123456.");

    private readonly TestLogger<SmtpEmailSender> _logger = new();

    [Fact]
    public async Task Given_AServerThatTakesTheSignIn_When_Sending_Then_TheMessageArrivesAsWritten()
    {
        using var smtp = TestSmtpServer.Accepting();

        var result = await Sender(smtp.Port).SendAsync(Message);

        result.IsSuccess.Should().BeTrue();
        var sent = smtp.Messages.Should().ContainSingle().Subject;
        sent.To.Mailboxes.Single().Address.Should().Be("ana@info.uaic.ro");
        sent.Subject.Should().Be("Your code 123456");
        sent.TextBody.Should().Contain("Your code is 123456.");
        _logger.Messages.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_AServerThatRefusesTheSignIn_When_Sending_Then_SendFailedAtSignIn()
    {
        using var smtp = TestSmtpServer.RefusingSignIn();

        var result = await Sender(smtp.Port).SendAsync(Message);

        result.Error.Should().Be(EmailErrors.SendFailed);
        smtp.Messages.Should().BeEmpty();
        _logger.Messages.Should().ContainSingle().Which.Should().Contain("at sign-in: AuthenticationException");
    }

    [Fact]
    public async Task Given_AServerThatRefusesTheMessage_When_Sending_Then_SendFailedAtSendWithTheServersReply()
    {
        using var smtp = TestSmtpServer.RefusingMessages();

        var result = await Sender(smtp.Port).SendAsync(Message);

        result.Error.Should().Be(EmailErrors.SendFailed);
        _logger.Messages.Should().ContainSingle().Which.Should()
            .Contain("at send: SmtpCommandException, 554 Message refused (SYNTHETIC)");
    }

    [Fact]
    public async Task Given_AServerThatDropsTheLineAtQuit_When_Sending_Then_TheEmailHasGoneAndItIsASuccess()
    {
        using var smtp = TestSmtpServer.DroppingTheLineAtQuit();

        var result = await Sender(smtp.Port, userName: "").SendAsync(Message);

        result.IsSuccess.Should().BeTrue();
        _logger.Messages.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_AServerThatNeverAnswers_When_Sending_Then_SendFailedAfterTheTimeoutAtConnect()
    {
        using var smtp = TestSmtpServer.Silent();

        var result = await Sender(smtp.Port, timeoutSeconds: 1).SendAsync(Message);

        // MailKit's own timeout and the adapter's deadline are the same second, so either may end it: both are a timeout.
        result.Error.Should().Be(EmailErrors.SendFailed);
        _logger.Messages.Should().ContainSingle().Which.Should().Contain("at connect: Timeout");
    }

    [Fact]
    public async Task Given_SslOnConnectToAServerWithoutTls_When_Sending_Then_SendFailedAtConnect()
    {
        using var smtp = TestSmtpServer.Accepting();

        var result = await Sender(smtp.Port, security: SmtpSecurity.SslOnConnect, timeoutSeconds: 5).SendAsync(Message);

        result.Error.Should().Be(EmailErrors.SendFailed);
        smtp.Messages.Should().BeEmpty();
        _logger.Messages.Should().ContainSingle().Which.Should().Contain("at connect:");
    }

    [Fact]
    public async Task Given_StartTlsToAPortNobodyListensOn_When_Sending_Then_SendFailedAtConnect()
    {
        int closedPort;
        using (var smtp = TestSmtpServer.Accepting())
        {
            closedPort = smtp.Port;
        }

        var result = await Sender(closedPort, security: SmtpSecurity.StartTls, timeoutSeconds: 5).SendAsync(Message);

        result.Error.Should().Be(EmailErrors.SendFailed);
        _logger.Messages.Should().ContainSingle().Which.Should().Contain("at connect: SocketException");
    }

    [Fact]
    public async Task Given_TheCallerCancelled_When_Sending_Then_TheCancellationIsNotTurnedIntoAFailure()
    {
        using var smtp = TestSmtpServer.Accepting();
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        var send = () => Sender(smtp.Port).SendAsync(Message, cancelled.Token);

        await send.Should().ThrowAsync<OperationCanceledException>();
        smtp.Messages.Should().BeEmpty();
    }

    private SmtpEmailSender Sender(
        int port, string userName = TestSmtpServer.UserName, SmtpSecurity security = SmtpSecurity.None, int timeoutSeconds = 15)
    {
        var options = new EmailOptions
        {
            Mode = EmailMode.Smtp,
            From = "CampusCanteen <canteen@canteen.example>",
            Smtp = new SmtpSettings
            {
                Host = "127.0.0.1",
                Port = port,
                Security = security,
                TimeoutSeconds = timeoutSeconds,
                UserName = userName,
                Password = TestSmtpServer.Password,
            },
        };
        return new SmtpEmailSender(Options.Create(options), TestClock.MondayMorning(), _logger);
    }
}
