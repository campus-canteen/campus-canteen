using System.Net.Http.Headers;
using System.Text;

using CampusCanteen.Api.Common.Email;
using CampusCanteen.Domain.Common;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.IntegrationTests.Common.Email;

/// <summary>
/// <see cref="GmailApiEmailSender"/> on its own (teacher's review MIN-01, step F7, D56): against <see cref="TestGmailApi"/>,
/// a real HTTP server, for what Google is sent and how its answers are taken, and against a scripted
/// <see cref="HttpMessageHandler"/> for the answers that server does not give (a token answer with no token, error
/// bodies that are not Google's shape, a network failure). The access token's lifetime runs on <see cref="TestClock"/>.
/// </summary>
public sealed class GmailApiEmailSenderTests
{
    private static readonly EmailMessage Message = new("ana@info.uaic.ro", "Your code 123456", "Your code is 123456.", "<p>Your code is <b>123456</b>.</p>");

    private readonly TestClock _clock = TestClock.MondayMorning();
    private readonly TestLogger<GmailApiEmailSender> _logger = new();

    [Fact]
    public async Task Given_GoogleAccepting_When_Sending_Then_TheRefreshTokenIsExchangedAndTheMessageSentWithTheBearer()
    {
        await using var gmail = TestGmailApi.Accepting();
        using var sender = Sender(gmail.Settings());

        var result = await sender.SendAsync(Message);

        result.IsSuccess.Should().BeTrue();
        gmail.TokenRequests.Should().ContainSingle().Which.Should().BeEquivalentTo(new Dictionary<string, string>
        {
            ["grant_type"] = "refresh_token",
            ["client_id"] = TestGmailApi.ClientId,
            ["client_secret"] = TestGmailApi.ClientSecret,
            ["refresh_token"] = TestGmailApi.RefreshToken,
        });
        gmail.Sent.Should().ContainSingle().Which.Authorization.Should().Be("Bearer access-1");
    }

    [Fact]
    public async Task Given_GoogleAccepting_When_Sending_Then_TheRawMessageHasTheRecipientSubjectAndBothParts()
    {
        await using var gmail = TestGmailApi.Accepting();
        using var sender = Sender(gmail.Settings());

        await sender.SendAsync(Message);

        var sent = gmail.Sent.Single().Message;
        sent.To.Mailboxes.Single().Address.Should().Be("ana@info.uaic.ro");
        sent.From.Mailboxes.Single().Address.Should().Be("canteen@canteen.example");
        sent.Subject.Should().Be("Your code 123456");
        sent.TextBody.Should().Contain("Your code is 123456.");
        sent.HtmlBody.Should().Contain("<b>123456</b>");
    }

    [Fact]
    public async Task Given_AKeptTokenNotYetNearItsEnd_When_SendingAgain_Then_ItIsReused()
    {
        await using var gmail = TestGmailApi.Accepting();
        using var sender = Sender(gmail.Settings());
        await sender.SendAsync(Message);
        // Google's tokens last 3599 s and the adapter asks again 60 s before the end: one second short of that.
        _clock.Advance(TimeSpan.FromSeconds(3599 - 60 - 1));

        await sender.SendAsync(Message);

        gmail.TokenRequests.Should().ContainSingle();
        gmail.Sent.Select(sent => sent.Authorization).Should().Equal("Bearer access-1", "Bearer access-1");
    }

    [Fact]
    public async Task Given_AKeptTokenAMinuteFromItsEnd_When_SendingAgain_Then_ANewOneIsAskedFor()
    {
        await using var gmail = TestGmailApi.Accepting();
        using var sender = Sender(gmail.Settings());
        await sender.SendAsync(Message);
        _clock.Advance(TimeSpan.FromSeconds(3599 - 60));

        await sender.SendAsync(Message);

        gmail.TokenRequests.Should().HaveCount(2);
        gmail.Sent.Select(sent => sent.Authorization).Should().Equal("Bearer access-1", "Bearer access-2");
    }

    [Fact]
    public async Task Given_TheRefreshTokenRefused_When_Sending_Then_SendFailedWithGooglesWordsAndNothingSent()
    {
        await using var gmail = TestGmailApi.RefusingTheToken();
        using var sender = Sender(gmail.Settings());

        var result = await sender.SendAsync(Message);

        result.Error.Should().Be(EmailErrors.SendFailed);
        gmail.Sent.Should().BeEmpty();
        _logger.Messages.Should().ContainSingle().Which.Should()
            .Contain("TokenRefused").And.Contain("400 invalid_grant Token has been expired or revoked.");
    }

    [Fact]
    public async Task Given_ATokenAnswerThatIsAPage_When_Sending_Then_SendFailedAsNoAccessToken()
    {
        await using var gmail = TestGmailApi.AnsweringTheTokenWithAPage();
        using var sender = Sender(gmail.Settings());

        var result = await sender.SendAsync(Message);

        result.Error.Should().Be(EmailErrors.SendFailed);
        _logger.Messages.Should().ContainSingle().Which.Should().Contain("the answer had no access token");
    }

    [Fact]
    public async Task Given_ATokenAnswerWithoutAnAccessToken_When_Sending_Then_SendFailedAndNothingSent()
    {
        var google = new ScriptedGoogle(Json(HttpStatusCode.OK, """{"expires_in": 3599}"""));
        using var sender = Sender(ScriptedSettings(), google);

        var result = await sender.SendAsync(Message);

        result.Error.Should().Be(EmailErrors.SendFailed);
        google.Requests.Should().Equal("POST https://token.test/token");
        _logger.Messages.Should().ContainSingle().Which.Should().Contain("the answer had no access token");
    }

    [Theory]
    [InlineData("""[]""", "500 (no error in the answer)")]
    [InlineData("""{}""", "500 (no error in the answer)")]
    [InlineData("""<html>Bad gateway</html>""", "500 (an answer that is not JSON)")]
    [InlineData("""{"error": 42, "error_description": "only words count"}""", "500 only words count")]
    public async Task Given_ARefusedTokenWithAnOddBody_When_Sending_Then_SendFailedAndTheLogSaysWhatCouldBeRead(string body, string logged)
    {
        var google = new ScriptedGoogle(Json(HttpStatusCode.InternalServerError, body));
        using var sender = Sender(ScriptedSettings(), google);

        var result = await sender.SendAsync(Message);

        result.Error.Should().Be(EmailErrors.SendFailed);
        _logger.Messages.Should().ContainSingle().Which.Should().Contain($"TokenRefused, {logged}.");
    }

    [Fact]
    public async Task Given_TheSendFailing_When_Sending_Then_SendFailedWithGmailsStatusAndMessage()
    {
        await using var gmail = TestGmailApi.FailingTheSend();
        using var sender = Sender(gmail.Settings());

        var result = await sender.SendAsync(Message);

        result.Error.Should().Be(EmailErrors.SendFailed);
        _logger.Messages.Should().ContainSingle().Which.Should().Contain("SendRefused, 500 INTERNAL Backend Error.");
    }

    [Theory]
    [InlineData("""{"error": "a string, not Gmail's object"}""", "403 (no error in the answer)")]
    [InlineData("""{"error": {"status": 7, "message": "Daily limit"}}""", "403 Daily limit")]
    [InlineData("""not json""", "403 (an answer that is not JSON)")]
    public async Task Given_ARefusedSendWithAnOddBody_When_Sending_Then_SendFailedAndTheLogSaysWhatCouldBeRead(string body, string logged)
    {
        var google = new ScriptedGoogle(Token("access-1"), Json(HttpStatusCode.Forbidden, body));
        using var sender = Sender(ScriptedSettings(), google);

        var result = await sender.SendAsync(Message);

        result.Error.Should().Be(EmailErrors.SendFailed);
        _logger.Messages.Should().ContainSingle().Which.Should().Contain($"SendRefused, {logged}.");
    }

    [Fact]
    public async Task Given_TheKeptTokenRefusedAsUnauthorised_When_SendingTheNextEmail_Then_ANewTokenIsAskedForAndItGoes()
    {
        await using var gmail = TestGmailApi.RefusingTheFirstSendAsUnauthorised();
        using var sender = Sender(gmail.Settings());
        var first = await sender.SendAsync(Message);

        var second = await sender.SendAsync(Message);

        first.Error.Should().Be(EmailErrors.SendFailed);
        second.IsSuccess.Should().BeTrue();
        gmail.TokenRequests.Should().HaveCount(2);
        gmail.Sent.Should().ContainSingle().Which.Authorization.Should().Be("Bearer access-2");
    }

    [Fact]
    public async Task Given_AnotherRefusalOfTheSend_When_SendingTheNextEmail_Then_TheKeptTokenIsReused()
    {
        var google = new ScriptedGoogle(Token("access-1"), Json(HttpStatusCode.InternalServerError, "{}"), Json(HttpStatusCode.OK, "{}"));
        using var sender = Sender(ScriptedSettings(), google);
        await sender.SendAsync(Message);

        var second = await sender.SendAsync(Message);

        second.IsSuccess.Should().BeTrue();
        google.Requests.Should().Equal("POST https://token.test/token", "POST https://send.test/send", "POST https://send.test/send");
    }

    [Fact]
    public async Task Given_GoogleSilent_When_Sending_Then_SendFailedAfterTheTimeout()
    {
        await using var gmail = TestGmailApi.Silent();
        using var sender = Sender(gmail.Settings(timeoutSeconds: 1));

        var result = await sender.SendAsync(Message);

        result.Error.Should().Be(EmailErrors.SendFailed);
        _logger.Messages.Should().ContainSingle().Which.Should().Contain("Timeout, no answer within 1 s");
    }

    [Fact]
    public async Task Given_TheNetworkFailing_When_Sending_Then_SendFailedAndLoggedAsNetwork()
    {
        var google = new ScriptedGoogle(_ => throw new HttpRequestException("No route to host (SYNTHETIC)."));
        using var sender = Sender(ScriptedSettings(), google);

        var result = await sender.SendAsync(Message);

        result.Error.Should().Be(EmailErrors.SendFailed);
        _logger.Messages.Should().ContainSingle().Which.Should().Contain("Network, No route to host (SYNTHETIC).");
    }

    [Fact]
    public async Task Given_TheCallerCancelled_When_Sending_Then_TheCancellationIsNotTurnedIntoAFailure()
    {
        var google = new ScriptedGoogle(Token("access-1"));
        using var sender = Sender(ScriptedSettings(), google);
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        var send = () => sender.SendAsync(Message, cancelled.Token);

        await send.Should().ThrowAsync<OperationCanceledException>();
        google.Requests.Should().BeEmpty();
    }

    private static (string, string)[] ScriptedSettings() =>
    [
        ("Email:Gmail:TokenUri", "https://token.test/token"),
        ("Email:Gmail:SendUri", "https://send.test/send"),
        ("Email:Gmail:TimeoutSeconds", "15"),
    ];

    private static Func<HttpRequestMessage, HttpResponseMessage> Token(string accessToken) =>
        Json(HttpStatusCode.OK, $$"""{"access_token": "{{accessToken}}", "expires_in": 3599}""");

    private static Func<HttpRequestMessage, HttpResponseMessage> Json(HttpStatusCode status, string body) =>
        _ => new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, MediaTypeHeaderValue.Parse("application/json")) };

    private GmailApiEmailSender Sender((string Key, string Value)[] settings, HttpMessageHandler? handler = null)
    {
        var value = settings.ToDictionary(setting => setting.Key, setting => setting.Value);
        var options = new EmailOptions
        {
            Mode = EmailMode.GmailApi,
            From = "CampusCanteen <canteen@canteen.example>",
            Gmail = new GmailSettings
            {
                ClientId = TestGmailApi.ClientId,
                ClientSecret = TestGmailApi.ClientSecret,
                RefreshToken = TestGmailApi.RefreshToken,
                TimeoutSeconds = int.Parse(value["Email:Gmail:TimeoutSeconds"], System.Globalization.CultureInfo.InvariantCulture),
                TokenUri = new Uri(value["Email:Gmail:TokenUri"]),
                SendUri = new Uri(value["Email:Gmail:SendUri"]),
            },
        };
        return new GmailApiEmailSender(new Clients(handler), Options.Create(options), _clock, _logger);
    }

    // A real HttpClient for TestGmailApi, or one on the scripted handler.
    private sealed class Clients(HttpMessageHandler? handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => handler is null ? new HttpClient() : new HttpClient(handler, disposeHandler: false);
    }

    // Answers each request with the next scripted answer, and keeps "METHOD uri" of each.
    private sealed class ScriptedGoogle(params Func<HttpRequestMessage, HttpResponseMessage>[] answers) : HttpMessageHandler
    {
        private readonly Queue<Func<HttpRequestMessage, HttpResponseMessage>> _answers = new(answers);
        private readonly List<string> _requests = [];

        public IReadOnlyList<string> Requests => _requests;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            _requests.Add($"{request.Method} {request.RequestUri}");
            return Task.FromResult(_answers.Dequeue()(request));
        }
    }
}
