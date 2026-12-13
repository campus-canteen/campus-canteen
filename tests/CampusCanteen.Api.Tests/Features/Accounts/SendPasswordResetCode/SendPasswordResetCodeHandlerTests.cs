using CampusCanteen.Api.Features.Accounts.SendPasswordResetCode;
using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Domain.Accounts;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Tests.Features.Accounts.SendPasswordResetCode;

public class SendPasswordResetCodeHandlerTests
{
    private const string Email = "ana@info.uaic.ro";

    private readonly TestClock _clock = TestClock.MondayMorning();
    private readonly FakeAccountRepository _accounts = new();
    private readonly FakePendingPasswordResetRepository _resets = new();
    private readonly FakePasswordHasher _hasher = new();
    private readonly FakeVerificationCodes _codes = new("123456", "654321");
    private readonly FakeEmailSender _email = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    private DateTime Now => _clock.GetUtcNow().UtcDateTime;

    private SendPasswordResetCodeHandler Handler => new(
        _accounts, _resets, _hasher, _codes, _email, _unitOfWork, _clock.ToCanteenClock(), Options.Create(SignUp()));

    [Fact]
    [Trait("Rule", "R25")]
    public async Task Given_AStudent_When_AskingForAResetCode_Then_SendsTheCodeStoresOnlyItsHashAndSavesOnce()
    {
        var student = Student();

        var result = await Handler.HandleAsync(new SendPasswordResetCodeCommand(" Ana@Info.UAIC.ro "), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        var reset = _resets.Resets.Should().ContainSingle().Subject;
        reset.AccountId.Should().Be(student.Id);
        reset.CodeHash.Should().Be("hashed:123456");
        reset.ExpiresAtUtc.Should().Be(Now.AddMinutes(15));
        var mail = _email.Sent.Should().ContainSingle().Subject;
        mail.To.Should().Be(Email);
        mail.Subject.Should().EndWith("123456");
        mail.Body.Should().Contain("123456").And.Contain("15 minutes");
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    [Trait("Decision", "D57")]
    public async Task Given_Romanian_When_AskingForAResetCode_Then_TheEmailIsInRomanian()
    {
        Student();

        await Handler.HandleAsync(new SendPasswordResetCodeCommand(Email, "ro"), CancellationToken.None);

        _email.Sent.Should().ContainSingle().Which.Subject.Should().Be("Codul tău de resetare a parolei CampusCanteen: 123456");
    }

    [Fact]
    [Trait("Decision", "D68")]
    public async Task Given_AStoredLanguage_When_AskingFromAPageInAnother_Then_TheEmailIsInTheStoredOne()
    {
        Student().ChangeProfile(new ProfileChange(null, "ro", null));

        await Handler.HandleAsync(new SendPasswordResetCodeCommand(Email, "fr"), CancellationToken.None);

        _email.Sent.Should().ContainSingle().Which.Subject.Should().Be("Codul tău de resetare a parolei CampusCanteen: 123456");
    }

    [Theory]
    [Trait("Rule", "R25")]
    [InlineData(null, "Account.EmailRequired")]
    [InlineData("not-an-email", "Account.EmailInvalid")]
    public async Task Given_AMissingOrMalformedEmail_When_AskingForAResetCode_Then_ReturnsItsCodeAndLooksNothingUp(string? email, string code)
    {
        var result = await Handler.HandleAsync(new SendPasswordResetCodeCommand(email), CancellationToken.None);

        result.Error.Code.Should().Be(code);
        _email.Sent.Should().BeEmpty();
    }

    [Fact]
    [Trait("Rule", "R25")]
    public async Task Given_AnUnknownEmail_When_AskingForAResetCode_Then_SucceedsAndSendsHashesAndStoresNothing()
    {
        var result = await Handler.HandleAsync(new SendPasswordResetCodeCommand("nobody@info.uaic.ro"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _email.Sent.Should().BeEmpty();
        _hasher.HashCount.Should().Be(0);
        _resets.Resets.Should().BeEmpty();
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Theory]
    [Trait("Rule", "R25")]
    [InlineData(AccountRole.Manager)]
    [InlineData(AccountRole.CounterStaff)]
    [InlineData(AccountRole.Administrator)]
    public async Task Given_AStaffOrAdministratorEmail_When_AskingForAResetCode_Then_SucceedsAndSendsNothing(AccountRole role)
    {
        await _accounts.AddAsync(AccountBuilder.With("staff@canteen.example", role));

        var result = await Handler.HandleAsync(new SendPasswordResetCodeCommand("staff@canteen.example"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _email.Sent.Should().BeEmpty();
        _resets.Resets.Should().BeEmpty();
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R25")]
    public async Task Given_ACodeSentLessThanAMinuteAgo_When_AskingAgain_Then_SucceedsAndSendsHashesAndChangesNothing()
    {
        var reset = Pending(Student());
        var hashes = _hasher.HashCount;
        _clock.Advance(TimeSpan.FromSeconds(30));

        var result = await Handler.HandleAsync(new SendPasswordResetCodeCommand(Email), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _email.Sent.Should().BeEmpty();
        _hasher.HashCount.Should().Be(hashes);
        reset.CodeHash.Should().Be("hashed:111111");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R25")]
    public async Task Given_ACodeSentAMinuteAgo_When_AskingAgain_Then_SendsANewCodeAndRenewsTheSameReset()
    {
        var reset = Pending(Student());
        _clock.Advance(TimeSpan.FromSeconds(60));

        var result = await Handler.HandleAsync(new SendPasswordResetCodeCommand(Email, "fr"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _resets.Resets.Should().ContainSingle().Which.Should().BeSameAs(reset);
        reset.CodeHash.Should().Be("hashed:123456");
        reset.SentAtUtc.Should().Be(Now);
        _email.Sent.Should().ContainSingle().Which.Subject.Should().Be("Votre code de réinitialisation CampusCanteen : 123456");
        _resets.UpdateCount.Should().Be(1);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R25")]
    public async Task Given_AMailServerThatRefuses_When_AskingForAResetCode_Then_SucceedsAndStoresNothing()
    {
        Student();
        _email.NextError = EmailErrors.SendFailed;

        var result = await Handler.HandleAsync(new SendPasswordResetCodeCommand(Email), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _resets.Resets.Should().BeEmpty();
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R25")]
    public async Task Given_AMailServerThatRefuses_When_AskingAgain_Then_SucceedsAndKeepsTheOldCode()
    {
        var reset = Pending(Student());
        _clock.Advance(TimeSpan.FromMinutes(2));
        _email.NextError = EmailErrors.SendFailed;

        var result = await Handler.HandleAsync(new SendPasswordResetCodeCommand(Email), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        reset.CodeHash.Should().Be("hashed:111111");
        _resets.UpdateCount.Should().Be(0);
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_AddFails_When_AskingForAResetCode_Then_SucceedsAndDoesNotSave()
    {
        Student();
        _resets.NextAddError = ConcurrencyErrors.Conflict;

        var result = await Handler.HandleAsync(new SendPasswordResetCodeCommand(Email), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_UpdateFails_When_AskingAgain_Then_SucceedsAndDoesNotSave()
    {
        Pending(Student());
        _clock.Advance(TimeSpan.FromMinutes(2));
        _resets.NextUpdateError = AccountErrors.CodeWrong;

        var result = await Handler.HandleAsync(new SendPasswordResetCodeCommand(Email), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_TheSaveLosesARace_When_AskingForAResetCode_Then_StillSucceeds()
    {
        Student();
        _unitOfWork.NextSaveError = ConcurrencyErrors.Conflict;

        var result = await Handler.HandleAsync(new SendPasswordResetCodeCommand(Email), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
    }

    private static StudentSignUpOptions SignUp() => new() { StudentEmailDomains = ["info.uaic.ro"] };

    private Account Student()
    {
        var student = AccountBuilder.With(Email);
        _ = _accounts.AddAsync(student).Result;
        return student;
    }

    private PendingPasswordReset Pending(Account student)
    {
        var reset = PendingPasswordReset.Start(student.Id, "hashed:111111", Now, VerificationPolicy.Default);
        _ = _resets.AddAsync(reset).Result;
        return reset;
    }
}
