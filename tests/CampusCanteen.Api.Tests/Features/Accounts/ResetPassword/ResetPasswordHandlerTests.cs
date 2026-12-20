using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Features.Accounts.ResetPassword;
using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Domain.Accounts;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Tests.Features.Accounts.ResetPassword;

public class ResetPasswordHandlerTests
{
    private const string Email = "ana@info.uaic.ro";
    private const string Code = "123456";
    private const string NewPassword = "another-horse";

    private readonly TestClock _clock = TestClock.MondayMorning();
    private readonly FakeAccountRepository _accounts = new();
    private readonly FakePendingPasswordResetRepository _resets = new();
    private readonly FakePasswordHasher _hasher = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeAccountSessionRepository _sessions = new();
    private readonly Account _student = AccountBuilder.With(Email);
    private readonly PendingPasswordReset _reset;
    private readonly SignInThrottle _throttle;

    public ResetPasswordHandlerTests()
    {
        _ = _accounts.AddAsync(_student).Result;
        _reset = PendingPasswordReset.Start(_student.Id, "hashed:" + Code, _clock.GetUtcNow().UtcDateTime, VerificationPolicy.Default);
        _ = _resets.AddAsync(_reset).Result;
        _throttle = new SignInThrottle(_clock, Options.Create(new CanteenOptions()));
    }

    private void LockTheSignIn()
    {
        for (var i = 0; i < 5; i++)
        {
            _throttle.Failed(Email, "10.0.0.7");
        }
    }

    private ResetPasswordHandler Handler => new(
        _accounts, _resets, _sessions, _hasher, _unitOfWork, _clock.ToCanteenClock(),
        Options.Create(new StudentSignUpOptions { StudentEmailDomains = ["info.uaic.ro"] }),
        _throttle);

    [Fact]
    [Trait("Rule", "R25")]
    public async Task Given_TheRightCode_When_Resetting_Then_SetsThePasswordWithANewStampRemovesTheResetAndSavesOnce()
    {
        var stamp = _student.SecurityStamp;

        var result = await Handler.HandleAsync(new ResetPasswordCommand(" ANA@info.uaic.ro ", " 123456 ", NewPassword), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _student.PasswordHash.Should().Be("hashed:" + NewPassword);
        _student.SecurityStamp.Should().NotBe(stamp);
        _resets.Resets.Should().BeEmpty();
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Theory]
    [Trait("Rule", "R15")]
    [InlineData(null, NewPassword, "Account.EmailRequired")]
    [InlineData("ana", NewPassword, "Account.EmailInvalid")]
    [InlineData(Email, "short", "Account.PasswordTooShort")]
    [InlineData(Email, null, "Account.PasswordTooShort")]
    public async Task Given_AMalformedRequest_When_Resetting_Then_ReturnsItsCodeAndCountsNothing(string? email, string? password, string code)
    {
        var result = await Handler.HandleAsync(new ResetPasswordCommand(email, "000000", password), CancellationToken.None);

        result.Error.Code.Should().Be(code);
        _reset.FailedAttempts.Should().Be(0);
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R15")]
    public async Task Given_APasswordOf129Characters_When_Resetting_Then_ReturnsPasswordTooLong()
    {
        var result = await Handler.HandleAsync(new ResetPasswordCommand(Email, Code, new string('x', 129)), CancellationToken.None);

        result.Error.Code.Should().Be("Account.PasswordTooLong");
        _resets.Resets.Should().ContainSingle();
    }

    [Fact]
    [Trait("Rule", "R25")]
    public async Task Given_AnUnknownEmail_When_Resetting_Then_ReturnsCodeWrongAndSavesNothing()
    {
        var result = await Handler.HandleAsync(new ResetPasswordCommand("nobody@info.uaic.ro", Code, NewPassword), CancellationToken.None);

        result.Error.Code.Should().Be("Account.CodeWrong");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R25")]
    public async Task Given_AStaffEmail_When_Resetting_Then_ReturnsCodeWrongAndKeepsItsPassword()
    {
        var manager = AccountBuilder.With("manager@canteen.example", AccountRole.Manager);
        await _accounts.AddAsync(manager);

        var result = await Handler.HandleAsync(new ResetPasswordCommand("manager@canteen.example", Code, NewPassword), CancellationToken.None);

        result.Error.Code.Should().Be("Account.CodeWrong");
        manager.PasswordHash.Should().Be("hashed:" + AccountBuilder.Password);
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R25")]
    public async Task Given_AStudentWithNoResetWaiting_When_Resetting_Then_ReturnsCodeWrongAndSavesNothing()
    {
        await _resets.RemoveAsync(_reset);

        var result = await Handler.HandleAsync(new ResetPasswordCommand(Email, Code, NewPassword), CancellationToken.None);

        result.Error.Code.Should().Be("Account.CodeWrong");
        _student.PasswordHash.Should().Be("hashed:" + AccountBuilder.Password);
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Theory]
    [Trait("Rule", "R25")]
    [InlineData("654321")]
    [InlineData("12345")]
    [InlineData("12345a")]
    [InlineData(null)]
    public async Task Given_AWrongCode_When_Resetting_Then_ReturnsCodeWrongAndSavesTheCountedAttempt(string? code)
    {
        var result = await Handler.HandleAsync(new ResetPasswordCommand(Email, code, NewPassword), CancellationToken.None);

        result.Error.Code.Should().Be("Account.CodeWrong");
        _reset.FailedAttempts.Should().Be(1);
        _student.PasswordHash.Should().Be("hashed:" + AccountBuilder.Password);
        _resets.UpdateCount.Should().Be(1);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R25")]
    public async Task Given_AnExpiredCode_When_Resetting_Then_ReturnsCodeExpired()
    {
        _clock.Advance(TimeSpan.FromMinutes(15));

        var result = await Handler.HandleAsync(new ResetPasswordCommand(Email, Code, NewPassword), CancellationToken.None);

        result.Error.Code.Should().Be("Account.CodeExpired");
        _student.PasswordHash.Should().Be("hashed:" + AccountBuilder.Password);
    }

    [Fact]
    [Trait("Rule", "R25")]
    public async Task Given_FourWrongCodes_When_TheFifthIsWrong_Then_ReturnsAttemptsExceededAndTheRightOneNoLongerWorks()
    {
        var now = _clock.GetUtcNow().UtcDateTime;
        _reset.Verify(false, now, VerificationPolicy.Default);
        _reset.Verify(false, now, VerificationPolicy.Default);
        _reset.Verify(false, now, VerificationPolicy.Default);
        _reset.Verify(false, now, VerificationPolicy.Default);

        var fifth = await Handler.HandleAsync(new ResetPasswordCommand(Email, "000000", NewPassword), CancellationToken.None);
        var right = await Handler.HandleAsync(new ResetPasswordCommand(Email, Code, NewPassword), CancellationToken.None);

        fifth.Error.Code.Should().Be("Account.CodeAttemptsExceeded");
        right.Error.Code.Should().Be("Account.CodeAttemptsExceeded");
        _student.PasswordHash.Should().Be("hashed:" + AccountBuilder.Password);
    }

    [Fact]
    public async Task Given_UpdatingTheAttemptFails_When_Resetting_Then_ReturnsTheErrorAndDoesNotSave()
    {
        _resets.NextUpdateError = AccountErrors.CodeWrong;

        var result = await Handler.HandleAsync(new ResetPasswordCommand(Email, "000000", NewPassword), CancellationToken.None);

        result.Error.Code.Should().Be("Account.CodeWrong");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R30")]
    public async Task Given_ALockedSignIn_When_ResettingWithTheRightCode_Then_TheLockIsLifted()
    {
        LockTheSignIn();

        var result = await Handler.HandleAsync(new ResetPasswordCommand(Email, Code, NewPassword), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _throttle.LockedFor(Email, "10.0.0.8").Should().BeNull();
    }

    [Fact]
    [Trait("Rule", "R30")]
    public async Task Given_ALockedSignIn_When_SavingTheNewPasswordFails_Then_TheLockStays()
    {
        LockTheSignIn();
        _unitOfWork.NextSaveError = ConcurrencyErrors.Conflict;

        var result = await Handler.HandleAsync(new ResetPasswordCommand(Email, Code, NewPassword), CancellationToken.None);

        result.Error.Code.Should().Be("Concurrency.Conflict");
        _throttle.LockedFor(Email, "10.0.0.8").Should().NotBeNull();
    }

    [Fact]
    [Trait("Rule", "R30")]
    public async Task Given_ALockedSignIn_When_TheCodeIsWrong_Then_TheLockStays()
    {
        LockTheSignIn();

        await Handler.HandleAsync(new ResetPasswordCommand(Email, "000000", NewPassword), CancellationToken.None);

        _throttle.LockedFor(Email, "10.0.0.8").Should().NotBeNull();
    }

    [Fact]
    public async Task Given_SavingTheAttemptFails_When_Resetting_Then_ReturnsTheSaveError()
    {
        _unitOfWork.NextSaveError = ConcurrencyErrors.Conflict;

        var result = await Handler.HandleAsync(new ResetPasswordCommand(Email, "000000", NewPassword), CancellationToken.None);

        result.Error.Code.Should().Be("Concurrency.Conflict");
    }

    [Fact]
    public async Task Given_UpdatingTheAccountFails_When_Resetting_Then_ReturnsTheErrorAndDoesNotSave()
    {
        _accounts.NextUpdateError = AccountErrors.NotFound(_student.Id);

        var result = await Handler.HandleAsync(new ResetPasswordCommand(Email, Code, NewPassword), CancellationToken.None);

        result.Error.Code.Should().Be("Account.NotFound");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_RemovingTheResetFails_When_Resetting_Then_ReturnsTheErrorAndDoesNotSave()
    {
        _resets.NextRemoveError = AccountErrors.CodeWrong;

        var result = await Handler.HandleAsync(new ResetPasswordCommand(Email, Code, NewPassword), CancellationToken.None);

        result.Error.Code.Should().Be("Account.CodeWrong");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_TheSaveLosesARace_When_Resetting_Then_ReturnsTheSaveError()
    {
        _unitOfWork.NextSaveError = ConcurrencyErrors.Conflict;

        var result = await Handler.HandleAsync(new ResetPasswordCommand(Email, Code, NewPassword), CancellationToken.None);

        result.Error.Code.Should().Be("Concurrency.Conflict");
    }

    [Fact]
    [Trait("Rule", "R44")]
    public async Task Given_TheRightCode_When_Resetting_Then_RemovesEverySessionOfTheAccount()
    {
        var now = _clock.GetUtcNow().UtcDateTime;
        _ = _sessions.AddAsync(AccountSession.Start(_student.Id, null, now).Value);
        _ = _sessions.AddAsync(AccountSession.Start(_student.Id, null, now).Value);

        await Handler.HandleAsync(new ResetPasswordCommand(Email, Code, NewPassword), CancellationToken.None);

        _sessions.Sessions.Should().BeEmpty();
    }

    [Fact]
    [Trait("Rule", "R44")]
    public async Task Given_AWrongCode_When_Resetting_Then_RemovesNoSession()
    {
        _ = _sessions.AddAsync(AccountSession.Start(_student.Id, null, _clock.GetUtcNow().UtcDateTime).Value);

        await Handler.HandleAsync(new ResetPasswordCommand(Email, "000000", NewPassword), CancellationToken.None);

        _sessions.Sessions.Should().ContainSingle();
    }
}
