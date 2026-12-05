using CampusCanteen.Api.Features.Accounts.SendRegistrationCode;
using CampusCanteen.Api.Features.Accounts.VerifyRegistration;
using CampusCanteen.Domain.Accounts;

using MimeKit;

namespace CampusCanteen.Api.IntegrationTests.Features.Accounts.SendRegistrationCode;

public sealed class SendRegistrationCodeEndpointTests : IDisposable
{
    private const string Email = "ana@info.uaic.ro";

    private readonly CanteenApiFactory _factory = new();
    private readonly HttpClient _client;

    public SendRegistrationCodeEndpointTests() => _client = _factory.CreateClient();

    private DateTime Now => _factory.Clock.GetUtcNow().UtcDateTime;

    [Fact]
    [Trait("Rule", "R24")]
    public async Task Given_ANewUniversityEmail_When_AskingForACode_Then_Returns202EmailsTheCodeAndStoresOnlyHashes()
    {
        var response = await _client.PostAsJsonAsync(
            ApiClientExtensions.RegisterCode, new SendRegistrationCodeRequest(" Ana@Info.UAIC.ro ", " Ana Pop ", "correct-horse"));

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var body = await response.Content.ReadFromJsonAsync<SendRegistrationCodeResponse>();
        body.Should().Be(new SendRegistrationCodeResponse(Email, Now.AddMinutes(15), Now.AddSeconds(60)));
        var code = _factory.LatestCodeFor(Email);
        code.Should().MatchRegex("^[0-9]{6}$");
        (await response.Content.ReadAsStringAsync()).Should().NotContain(code);
        var stored = await _factory.InDatabaseAsync(db => db.PendingRegistrations.AsNoTracking().SingleAsync());
        stored.Email.Should().Be(Email);
        stored.Name.Should().Be("Ana Pop");
        stored.PasswordHash.Should().NotContain("correct-horse");
        stored.CodeHash.Should().NotContain(code);
        (await _factory.InDatabaseAsync(db => db.Accounts.AsNoTracking().CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R23")]
    public async Task Given_AnEmailOfAnotherDomain_When_AskingForACode_Then_Returns400AndSendsAndStoresNothing()
    {
        var response = await _client.PostAsJsonAsync(
            ApiClientExtensions.RegisterCode, new SendRegistrationCodeRequest("ana@student.example", "Ana", "correct-horse"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.EmailDomainNotAllowed");
        _factory.LatestCodeFor("ana@student.example").Should().BeNull();
        (await _factory.InDatabaseAsync(db => db.PendingRegistrations.CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R15")]
    public async Task Given_AnEmailWithAnAccount_When_AskingForACode_Then_Returns409AndSendsNothing()
    {
        await _factory.AddAccountAsync(Email, AccountRole.Student);

        var response = await _client.PostAsJsonAsync(
            ApiClientExtensions.RegisterCode, new SendRegistrationCodeRequest(Email, "Ana", "correct-horse"));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.EmailTaken");
        _factory.LatestCodeFor(Email).Should().BeNull();
        (await _factory.InDatabaseAsync(db => db.PendingRegistrations.CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R24")]
    public async Task Given_ACodeSentJustNow_When_AskingAgain_Then_Returns429AndKeepsTheFirstCode()
    {
        await AskAsync();
        var first = await StoredAsync();
        _factory.Clock.Advance(TimeSpan.FromSeconds(30));

        var response = await _client.PostAsJsonAsync(
            ApiClientExtensions.RegisterCode, new SendRegistrationCodeRequest(Email, "Ana Two", "correct-horse"));

        response.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.CodeResendTooSoon");
        (await StoredAsync()).Should().BeEquivalentTo(first);
    }

    [Fact]
    [Trait("Rule", "R24")]
    public async Task Given_ACodeSentAMinuteAgo_When_AskingAgain_Then_Returns202AndRenewsTheSameSignUp()
    {
        await AskAsync();
        var first = await StoredAsync();
        _factory.Clock.Advance(TimeSpan.FromSeconds(60));

        var response = await _client.PostAsJsonAsync(
            ApiClientExtensions.RegisterCode, new SendRegistrationCodeRequest(Email, "Ana Two", "correct-horse"));

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var renewed = await StoredAsync();
        renewed.Id.Should().Be(first.Id);
        renewed.Name.Should().Be("Ana Two");
        renewed.SentAtUtc.Should().Be(Now);
        renewed.CodeHash.Should().NotBe(first.CodeHash);
    }

    [Fact]
    public async Task Given_AMailServerThatCannotBeReached_When_AskingForACode_Then_Returns503AndStoresNothing()
    {
        using var factory = new CanteenApiFactory(("Email:Mode", "Smtp"), ("Email:Smtp:Host", "127.0.0.1"), ("Email:Smtp:Port", "9"), ("Email:Smtp:Security", "None"));
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            ApiClientExtensions.RegisterCode, new SendRegistrationCodeRequest(Email, "Ana", "correct-horse"));

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        (await response.ReadProblemCodeAsync()).Should().Be("Email.SendFailed");
        (await factory.InDatabaseAsync(db => db.PendingRegistrations.CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R24")]
    public async Task Given_AnSmtpServer_When_AskingForACode_Then_SignsInSendsTextAndHtmlAndTheCodeVerifies()
    {
        using var smtp = TestSmtpServer.Accepting();
        using var factory = new CanteenApiFactory(smtp.Settings());
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            ApiClientExtensions.RegisterCode, new SendRegistrationCodeRequest(Email, "Ana", "correct-horse"));

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var mail = smtp.Messages.Should().ContainSingle().Subject;
        mail.To.Mailboxes.Should().ContainSingle().Which.Address.Should().Be(Email);
        mail.From.Mailboxes.Should().ContainSingle().Which.Address.Should().Be("no-reply@canteen.example");
        mail.Headers["Auto-Submitted"].Should().Be("auto-generated");
        mail.Body.Should().BeOfType<MultipartAlternative>();
        mail.Subject.Should().MatchRegex("^Your CampusCanteen code: [0-9]{6}$");
        var code = mail.Subject![^6..];
        mail.TextBody.Should().Contain(code);
        mail.HtmlBody.Should().Contain($">{code}</p>");
        (await factory.InDatabaseAsync(db => db.PendingRegistrations.CountAsync())).Should().Be(1);
        (await client.PostAsJsonAsync(ApiClientExtensions.RegisterVerify, new VerifyRegistrationRequest(Email, code)))
            .StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Theory]
    [Trait("Decision", "D57")]
    [InlineData("ro", "Codul tău CampusCanteen: ")]
    [InlineData("fr", "Votre code CampusCanteen : ")]
    [InlineData("en", "Your CampusCanteen code: ")]
    [InlineData("de", "Your CampusCanteen code: ")]
    public async Task Given_ALanguage_When_AskingForACode_Then_TheEmailIsInItAndTheMailFoldersCodeVerifies(string language, string subject)
    {
        var response = await _client.PostAsJsonAsync(
            ApiClientExtensions.RegisterCode, new SendRegistrationCodeRequest(Email, "Ana", "correct-horse", language));

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var code = _factory.LatestCodeFor(Email);
        code.Should().MatchRegex("^[0-9]{6}$");
        var mail = Directory.GetFiles(_factory.MailDirectory, "*.eml").Should().ContainSingle().Subject;
        (await File.ReadAllTextAsync(mail)).Should().Contain($"Subject: {subject}{code}\r\n");
        (await _client.PostAsJsonAsync(ApiClientExtensions.RegisterVerify, new VerifyRegistrationRequest(Email, code)))
            .StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    [Trait("Decision", "D57")]
    public async Task Given_AnSmtpServerAndRomanian_When_AskingForACode_Then_TheSubjectAndHtmlArriveInRomanian()
    {
        using var smtp = TestSmtpServer.Accepting();
        using var factory = new CanteenApiFactory(smtp.Settings());
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            ApiClientExtensions.RegisterCode, new SendRegistrationCodeRequest(Email, "Ana", "correct-horse", "ro"));

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var mail = smtp.Messages.Should().ContainSingle().Subject;
        mail.Subject.Should().MatchRegex("^Codul tău CampusCanteen: [0-9]{6}$");
        mail.TextBody.Should().Contain("în cel mult 15 minute.");
        mail.HtmlBody.Should().Contain("<html lang=\"ro\">").And.Contain("Dacă nu ai cerut tu acest cod");
    }

    [Fact]
    public async Task Given_AnSmtpServerThatRefusesTheSignIn_When_AskingForACode_Then_Returns503AndStoresNothing()
    {
        using var smtp = TestSmtpServer.RefusingSignIn();
        using var factory = new CanteenApiFactory(smtp.Settings());
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            ApiClientExtensions.RegisterCode, new SendRegistrationCodeRequest(Email, "Ana", "correct-horse"));

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        (await response.ReadProblemCodeAsync()).Should().Be("Email.SendFailed");
        smtp.Messages.Should().BeEmpty();
        (await factory.InDatabaseAsync(db => db.PendingRegistrations.CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_AnSmtpServerThatNeverAnswers_When_AskingForACode_Then_Returns503WithinTheTimeoutAndStoresNothing()
    {
        using var smtp = TestSmtpServer.Silent();
        using var factory = new CanteenApiFactory(smtp.Settings(timeoutSeconds: 1));
        using var client = factory.CreateClient();
        var waited = System.Diagnostics.Stopwatch.StartNew();

        var response = await client.PostAsJsonAsync(
            ApiClientExtensions.RegisterCode, new SendRegistrationCodeRequest(Email, "Ana", "correct-horse"));

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        (await response.ReadProblemCodeAsync()).Should().Be("Email.SendFailed");
        waited.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(10));
        (await factory.InDatabaseAsync(db => db.PendingRegistrations.CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R24")]
    public async Task Given_GmailsApi_When_AskingForACode_Then_TradesTheRefreshTokenSendsTextAndHtmlAndTheCodeVerifies()
    {
        await using var gmail = TestGmailApi.Accepting();
        using var factory = new CanteenApiFactory(gmail.Settings());
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            ApiClientExtensions.RegisterCode, new SendRegistrationCodeRequest(Email, "Ana", "correct-horse"));

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var tokenRequest = gmail.TokenRequests.Should().ContainSingle().Subject;
        tokenRequest.Should().Contain("grant_type", "refresh_token")
            .And.Contain("refresh_token", TestGmailApi.RefreshToken)
            .And.Contain("client_id", TestGmailApi.ClientId)
            .And.Contain("client_secret", TestGmailApi.ClientSecret);
        var sent = gmail.Sent.Should().ContainSingle().Subject;
        sent.Authorization.Should().Be("Bearer access-1");
        var mail = sent.Message;
        mail.To.Mailboxes.Should().ContainSingle().Which.Address.Should().Be(Email);
        mail.Headers["Auto-Submitted"].Should().Be("auto-generated");
        mail.Body.Should().BeOfType<MultipartAlternative>();
        mail.Subject.Should().MatchRegex("^Your CampusCanteen code: [0-9]{6}$");
        var code = mail.Subject![^6..];
        mail.HtmlBody.Should().Contain($">{code}</p>");
        (await client.PostAsJsonAsync(ApiClientExtensions.RegisterVerify, new VerifyRegistrationRequest(Email, code)))
            .StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Given_GmailsApi_When_TwoStudentsAskForACode_Then_TheAccessTokenIsAskedForOnce()
    {
        await using var gmail = TestGmailApi.Accepting();
        using var factory = new CanteenApiFactory(gmail.Settings());
        using var client = factory.CreateClient();

        (await client.PostAsJsonAsync(ApiClientExtensions.RegisterCode, new SendRegistrationCodeRequest(Email, "Ana", "correct-horse")))
            .StatusCode.Should().Be(HttpStatusCode.Accepted);
        (await client.PostAsJsonAsync(ApiClientExtensions.RegisterCode, new SendRegistrationCodeRequest("ion@info.uaic.ro", "Ion", "correct-horse")))
            .StatusCode.Should().Be(HttpStatusCode.Accepted);

        gmail.TokenRequests.Should().ContainSingle();
        gmail.Sent.Should().HaveCount(2).And.OnlyContain(sent => sent.Authorization == "Bearer access-1");
        (await factory.InDatabaseAsync(db => db.PendingRegistrations.CountAsync())).Should().Be(2);
    }

    [Fact]
    public async Task Given_GmailRefusingTheRefreshToken_When_AskingForACode_Then_Returns503SendsAndStoresNothing()
    {
        await using var gmail = TestGmailApi.RefusingTheToken();
        using var factory = new CanteenApiFactory(gmail.Settings());
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            ApiClientExtensions.RegisterCode, new SendRegistrationCodeRequest(Email, "Ana", "correct-horse"));

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        (await response.ReadProblemCodeAsync()).Should().Be("Email.SendFailed");
        gmail.Sent.Should().BeEmpty();
        (await factory.InDatabaseAsync(db => db.PendingRegistrations.CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_GmailsTokenAnsweredWithAPage_When_AskingForACode_Then_Returns503SendsAndStoresNothing()
    {
        await using var gmail = TestGmailApi.AnsweringTheTokenWithAPage();
        using var factory = new CanteenApiFactory(gmail.Settings());
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            ApiClientExtensions.RegisterCode, new SendRegistrationCodeRequest(Email, "Ana", "correct-horse"));

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        (await response.ReadProblemCodeAsync()).Should().Be("Email.SendFailed");
        gmail.Sent.Should().BeEmpty();
        (await factory.InDatabaseAsync(db => db.PendingRegistrations.CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_GmailFailingTheSend_When_AskingForACode_Then_Returns503AndStoresNothing()
    {
        await using var gmail = TestGmailApi.FailingTheSend();
        using var factory = new CanteenApiFactory(gmail.Settings());
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            ApiClientExtensions.RegisterCode, new SendRegistrationCodeRequest(Email, "Ana", "correct-horse"));

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        (await response.ReadProblemCodeAsync()).Should().Be("Email.SendFailed");
        (await factory.InDatabaseAsync(db => db.PendingRegistrations.CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_GmailRefusingTheKeptTokenOnce_When_AskingAgain_Then_TheSecondCodeGoesWithANewToken()
    {
        await using var gmail = TestGmailApi.RefusingTheFirstSendAsUnauthorised();
        using var factory = new CanteenApiFactory(gmail.Settings());
        using var client = factory.CreateClient();
        (await client.PostAsJsonAsync(ApiClientExtensions.RegisterCode, new SendRegistrationCodeRequest(Email, "Ana", "correct-horse")))
            .StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);

        var response = await client.PostAsJsonAsync(
            ApiClientExtensions.RegisterCode, new SendRegistrationCodeRequest(Email, "Ana", "correct-horse"));

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        gmail.TokenRequests.Should().HaveCount(2);
        gmail.Sent.Should().ContainSingle().Which.Authorization.Should().Be("Bearer access-2");
        (await factory.InDatabaseAsync(db => db.PendingRegistrations.CountAsync())).Should().Be(1);
    }

    [Fact]
    public async Task Given_GmailNeverAnswering_When_AskingForACode_Then_Returns503WithinTheTimeoutAndStoresNothing()
    {
        await using var gmail = TestGmailApi.Silent();
        using var factory = new CanteenApiFactory(gmail.Settings(timeoutSeconds: 1));
        using var client = factory.CreateClient();
        var waited = System.Diagnostics.Stopwatch.StartNew();

        var response = await client.PostAsJsonAsync(
            ApiClientExtensions.RegisterCode, new SendRegistrationCodeRequest(Email, "Ana", "correct-horse"));

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        (await response.ReadProblemCodeAsync()).Should().Be("Email.SendFailed");
        waited.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(10));
        (await factory.InDatabaseAsync(db => db.PendingRegistrations.CountAsync())).Should().Be(0);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private async Task AskAsync() =>
        (await _client.PostAsJsonAsync(ApiClientExtensions.RegisterCode, new SendRegistrationCodeRequest(Email, "Ana", "correct-horse")))
            .EnsureSuccessStatusCode();

    private Task<PendingRegistration> StoredAsync() =>
        _factory.InDatabaseAsync(db => db.PendingRegistrations.AsNoTracking().SingleAsync());
}
