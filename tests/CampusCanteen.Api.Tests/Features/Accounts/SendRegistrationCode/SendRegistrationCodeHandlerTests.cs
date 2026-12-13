using CampusCanteen.Api.Features.Accounts.SendRegistrationCode;
using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Domain.Accounts;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Tests.Features.Accounts.SendRegistrationCode;

public class SendRegistrationCodeHandlerTests
{
    private const string Email = "ana@info.uaic.ro";
    private const string Password = "correct-horse";

    private readonly TestClock _clock = TestClock.MondayMorning();
    private readonly FakeAccountRepository _accounts = new();
    private readonly FakePendingRegistrationRepository _registrations = new();
    private readonly FakePasswordHasher _hasher = new();
    private readonly FakeVerificationCodes _codes = new("123456", "654321");
    private readonly FakeEmailSender _email = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    private DateTime Now => _clock.GetUtcNow().UtcDateTime;

    private SendRegistrationCodeHandler Handler => new(
        _accounts, _registrations, _hasher, _codes, _email, _unitOfWork, _clock.ToCanteenClock(), Options.Create(SignUp()));

    [Fact]
    [Trait("Rule", "R24")]
    public async Task Given_ANewUniversityEmail_When_AskingForACode_Then_SendsTheCodeStoresOnlyHashesSavesOnceAndAnswersTheTimes()
    {
        var result = await Handler.HandleAsync(new SendRegistrationCodeCommand(" Ana@Info.UAIC.ro ", " Ana Pop ", Password), CancellationToken.None);

        result.Value.Should().Be(new SendRegistrationCodeResponse(Email, Now.AddMinutes(15), Now.AddSeconds(60)));
        var stored = _registrations.Registrations.Should().ContainSingle().Subject;
        stored.Name.Should().Be("Ana Pop");
        stored.PasswordHash.Should().Be("hashed:" + Password);
        stored.CodeHash.Should().Be("hashed:123456");
        var mail = _email.Sent.Should().ContainSingle().Subject;
        mail.To.Should().Be(Email);
        mail.Subject.Should().Contain("123456");
        mail.Body.Should().Contain("123456").And.Contain("15 minutes");
        mail.HtmlBody.Should().Contain("monospace").And.Contain(">123456</p>").And.Contain("15 minutes").And.NotContain("<a ").And.NotContain("<img");
        _accounts.Accounts.Should().BeEmpty();
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    [Trait("Decision", "D57")]
    public async Task Given_Romanian_When_AskingForACode_Then_TheEmailIsInRomanian()
    {
        var result = await Handler.HandleAsync(new SendRegistrationCodeCommand(Email, "Ana", Password, "ro"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _email.Sent.Should().ContainSingle().Which.Subject.Should().Be("Codul tău CampusCanteen: 123456");
    }

    [Fact]
    [Trait("Decision", "D57")]
    public async Task Given_ACodeSentInEnglish_When_AskingAgainInFrench_Then_TheNewEmailIsInFrench()
    {
        Pending();
        _clock.Advance(TimeSpan.FromSeconds(60));

        var result = await Handler.HandleAsync(new SendRegistrationCodeCommand(Email, "Ana", Password, "fr"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _email.Sent.Should().ContainSingle().Which.Subject.Should().Be("Votre code CampusCanteen : 123456");
    }

    [Fact]
    public async Task Given_AShortPassword_When_AskingForACode_Then_ReturnsPasswordTooShortHashesAndSendsNothing()
    {
        var result = await Handler.HandleAsync(new SendRegistrationCodeCommand(Email, "Ana", "short"), CancellationToken.None);

        result.Error.Code.Should().Be("Account.PasswordTooShort");
        _hasher.HashCount.Should().Be(0);
        _email.Sent.Should().BeEmpty();
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R23")]
    public async Task Given_AnEmailOfAnotherDomain_When_AskingForACode_Then_ReturnsEmailDomainNotAllowedAndSendsNothing()
    {
        var result = await Handler.HandleAsync(new SendRegistrationCodeCommand("ana@student.example", "Ana", Password), CancellationToken.None);

        result.Error.Code.Should().Be("Account.EmailDomainNotAllowed");
        _hasher.HashCount.Should().Be(0);
        _email.Sent.Should().BeEmpty();
        _registrations.Registrations.Should().BeEmpty();
    }

    [Fact]
    [Trait("Rule", "R15")]
    public async Task Given_AnEmailWithAnAccount_When_AskingForACode_Then_ReturnsEmailTakenAndSendsNothing()
    {
        await _accounts.AddAsync(AccountBuilder.With(Email));

        var result = await Handler.HandleAsync(new SendRegistrationCodeCommand("ANA@info.uaic.ro", "Ana", Password), CancellationToken.None);

        result.Error.Code.Should().Be("Account.EmailTaken");
        _email.Sent.Should().BeEmpty();
        _registrations.Registrations.Should().BeEmpty();
    }

    [Fact]
    [Trait("Rule", "R24")]
    public async Task Given_ACodeSentLessThanAMinuteAgo_When_AskingAgain_Then_ReturnsResendTooSoonHashesAndSendsNothing()
    {
        var pending = Pending();
        var hashes = _hasher.HashCount;
        _clock.Advance(TimeSpan.FromSeconds(30));

        var result = await Handler.HandleAsync(new SendRegistrationCodeCommand(Email, "Ana Two", Password), CancellationToken.None);

        result.Error.Code.Should().Be("Account.CodeResendTooSoon");
        _hasher.HashCount.Should().Be(hashes);
        _email.Sent.Should().BeEmpty();
        pending.CodeHash.Should().Be("hashed:111111");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R24")]
    public async Task Given_ACodeSentAMinuteAgo_When_AskingAgain_Then_SendsANewCodeAndRenewsTheSameSignUp()
    {
        var pending = Pending();
        _clock.Advance(TimeSpan.FromSeconds(60));

        var result = await Handler.HandleAsync(new SendRegistrationCodeCommand(Email, "Ana Two", "another-horse"), CancellationToken.None);

        result.Value.ResendAt.Should().Be(Now.AddSeconds(60));
        _registrations.Registrations.Should().ContainSingle().Which.Should().BeSameAs(pending);
        pending.Name.Should().Be("Ana Two");
        pending.PasswordHash.Should().Be("hashed:another-horse");
        pending.CodeHash.Should().Be("hashed:123456");
        _email.Sent.Should().ContainSingle().Which.Body.Should().Contain("123456");
        _registrations.UpdateCount.Should().Be(1);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_AMailServerThatRefuses_When_AskingForACode_Then_ReturnsSendFailedAndStoresNothing()
    {
        _email.NextError = EmailErrors.SendFailed;

        var result = await Handler.HandleAsync(new SendRegistrationCodeCommand(Email, "Ana", Password), CancellationToken.None);

        result.Error.Code.Should().Be("Email.SendFailed");
        _registrations.Registrations.Should().BeEmpty();
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_AMailServerThatRefuses_When_AskingAgain_Then_ReturnsSendFailedAndKeepsTheOldCode()
    {
        var pending = Pending();
        _clock.Advance(TimeSpan.FromMinutes(2));
        _email.NextError = EmailErrors.SendFailed;

        var result = await Handler.HandleAsync(new SendRegistrationCodeCommand(Email, "Ana Two", Password), CancellationToken.None);

        result.Error.Code.Should().Be("Email.SendFailed");
        pending.CodeHash.Should().Be("hashed:111111");
        pending.Name.Should().Be("Ana");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_AddFails_When_AskingForACode_Then_ReturnsTheErrorAndDoesNotSave()
    {
        _registrations.NextAddError = ConcurrencyErrors.Conflict;

        var result = await Handler.HandleAsync(new SendRegistrationCodeCommand(Email, "Ana", Password), CancellationToken.None);

        result.Error.Code.Should().Be("Concurrency.Conflict");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_UpdateFails_When_AskingAgain_Then_ReturnsTheErrorAndDoesNotSave()
    {
        Pending();
        _clock.Advance(TimeSpan.FromMinutes(2));
        _registrations.NextUpdateError = AccountErrors.RegistrationNotFound;

        var result = await Handler.HandleAsync(new SendRegistrationCodeCommand(Email, "Ana", Password), CancellationToken.None);

        result.Error.Code.Should().Be("Account.RegistrationNotFound");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_SaveFails_When_AskingForACode_Then_ReturnsTheSaveError()
    {
        _unitOfWork.NextSaveError = ConcurrencyErrors.Conflict;

        var result = await Handler.HandleAsync(new SendRegistrationCodeCommand(Email, "Ana", Password), CancellationToken.None);

        result.Error.Code.Should().Be("Concurrency.Conflict");
    }

    private static StudentSignUpOptions SignUp() => new() { StudentEmailDomains = ["info.uaic.ro"] };

    private PendingRegistration Pending()
    {
        var pending = PendingRegistration.Start(new NewRegistration(Email, "Ana", "hashed:pw", "hashed:111111"), Now, VerificationPolicy.Default);
        _ = _registrations.AddAsync(pending).Result;
        return pending;
    }
}
