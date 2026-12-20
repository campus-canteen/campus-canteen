using CampusCanteen.Api.Common;
using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Features.Accounts.ChangePassword;
using CampusCanteen.Domain.Accounts;

using Microsoft.Extensions.Options;

namespace CampusCanteen.Api.Tests.Features.Accounts.ChangePassword;

public class ChangePasswordHandlerTests
{
    private const string NewPassword = "a-new-password";

    private readonly Account _student = AccountBuilder.With("ana@info.uaic.ro");
    private readonly Account _admin = AccountBuilder.With("admin@canteen.example", AccountRole.Administrator);
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeAccountSessionRepository _sessions = new();
    private readonly FakeAccountRepository _accounts;
    private readonly SignInThrottle _throttle = new(TestClock.MondayMorning(), Options.Create(new CanteenOptions()));

    public ChangePasswordHandlerTests() => _accounts = new(_student, _admin);

    private ChangePasswordHandler Handler => new(_accounts, _sessions, new FakePasswordHasher(), _unitOfWork, _throttle);

    [Fact]
    [Trait("Rule", "R26")]
    public async Task Given_TheRightCurrentPassword_When_Changing_Then_SetsTheNewOneWithANewStampAndSavesOnce()
    {
        var stamp = _student.SecurityStamp;

        var result = await Handler.HandleAsync(
            new ChangePasswordCommand(_student.Id, AccountBuilder.Password, NewPassword), CancellationToken.None);

        result.Value.Account.Id.Should().Be(_student.Id);
        result.Value.SecurityStamp.Should().Be(_student.SecurityStamp).And.NotBe(stamp);
        _student.PasswordHash.Should().Be(FakePasswordHasher.Prefix + NewPassword);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R26")]
    public async Task Given_AnAdministrator_When_Changing_Then_KeepsItsTotpSecret()
    {
        await Handler.HandleAsync(new ChangePasswordCommand(_admin.Id, AccountBuilder.Password, NewPassword), CancellationToken.None);

        _admin.PasswordHash.Should().Be(FakePasswordHasher.Prefix + NewPassword);
        _admin.TotpSecret.Should().Be(AccountBuilder.TotpSecret);
    }

    [Theory]
    [Trait("Rule", "R26")]
    [InlineData("not-the-password")]
    [InlineData("")]
    [InlineData(null)]
    public async Task Given_AWrongCurrentPassword_When_Changing_Then_ReturnsCurrentPasswordWrongAndChangesNothing(string? current)
    {
        var stamp = _student.SecurityStamp;

        var result = await Handler.HandleAsync(new ChangePasswordCommand(_student.Id, current, NewPassword), CancellationToken.None);

        result.Error.Code.Should().Be("Account.CurrentPasswordWrong");
        _student.SecurityStamp.Should().Be(stamp);
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Theory]
    [Trait("Rule", "R15")]
    [InlineData("short", "Account.PasswordTooShort")]
    [InlineData(null, "Account.PasswordTooShort")]
    public async Task Given_ANewPasswordR15Refuses_When_Changing_Then_ReturnsItsErrorBeforeTheCurrentOne(string? password, string code)
    {
        var result = await Handler.HandleAsync(new ChangePasswordCommand(_student.Id, "not-the-password", password), CancellationToken.None);

        result.Error.Code.Should().Be(code);
    }

    [Fact]
    public async Task Given_AnAccountDeletedSinceSigningIn_When_Changing_Then_ReturnsNotFound()
    {
        var result = await Handler.HandleAsync(
            new ChangePasswordCommand(Guid.CreateVersion7(), AccountBuilder.Password, NewPassword), CancellationToken.None);

        result.Error.Code.Should().Be("Account.NotFound");
    }

    [Fact]
    public async Task Given_TheUpdateFails_When_Changing_Then_ReturnsItsErrorAndSavesNothing()
    {
        _accounts.NextUpdateError = AccountErrors.NotFound(_student.Id);

        var result = await Handler.HandleAsync(
            new ChangePasswordCommand(_student.Id, AccountBuilder.Password, NewPassword), CancellationToken.None);

        result.Error.Code.Should().Be("Account.NotFound");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_TheSaveFails_When_Changing_Then_ReturnsItsError()
    {
        _unitOfWork.NextSaveError = ConcurrencyErrors.Conflict;

        var result = await Handler.HandleAsync(
            new ChangePasswordCommand(_student.Id, AccountBuilder.Password, NewPassword), CancellationToken.None);

        result.Error.Code.Should().Be("Concurrency.Conflict");
    }

    [Fact]
    [Trait("Rule", "R30")]
    public async Task Given_FiveWrongCurrentPasswords_When_ChangingWithTheRightOne_Then_ReturnsTooManySignInsAndChangesNothing()
    {
        await WrongCurrentPasswordsAsync(5);

        var result = await Handler.HandleAsync(
            new ChangePasswordCommand(_student.Id, AccountBuilder.Password, NewPassword), CancellationToken.None);

        result.Error.Code.Should().Be("Account.TooManySignIns");
        _student.PasswordHash.Should().Be(FakePasswordHasher.Prefix + AccountBuilder.Password);
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R30")]
    public async Task Given_FourWrongCurrentPasswords_When_ChangingWithTheRightOne_Then_ChangesItAndClearsTheCount()
    {
        await WrongCurrentPasswordsAsync(4);
        await Handler.HandleAsync(new ChangePasswordCommand(_student.Id, AccountBuilder.Password, NewPassword), CancellationToken.None);
        await WrongCurrentPasswordsAsync(4);

        var result = await Handler.HandleAsync(new ChangePasswordCommand(_student.Id, NewPassword, "another-new-password"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    [Trait("Rule", "R30")]
    public async Task Given_WrongCurrentPasswords_When_SigningInOnTheSameEmail_Then_TheyCountAgainstTheSameLock()
    {
        await WrongCurrentPasswordsAsync(5);

        _throttle.LockedFor(_student.Email, "10.0.0.7").Should().NotBeNull();
        _throttle.LockedFor("someone-else@info.uaic.ro", "10.0.0.7").Should().BeNull();
    }

    private async Task WrongCurrentPasswordsAsync(int times)
    {
        for (var i = 0; i < times; i++)
        {
            await Handler.HandleAsync(new ChangePasswordCommand(_student.Id, "wrong-password", NewPassword), CancellationToken.None);
        }
    }

    [Fact]
    [Trait("Rule", "R44")]
    public async Task Given_TwoSessions_When_ChangingThePasswordFromOne_Then_KeepsItAndRemovesTheOther()
    {
        var now = TestClock.MondayMorning().GetUtcNow().UtcDateTime;
        var here = AccountSession.Start(_student.Id, "Edge · Windows", now).Value;
        var phone = AccountSession.Start(_student.Id, "Safari · iPhone", now).Value;
        _ = _sessions.AddAsync(here);
        _ = _sessions.AddAsync(phone);

        var result = await Handler.HandleAsync(
            new ChangePasswordCommand(_student.Id, AccountBuilder.Password, NewPassword, here.Id), CancellationToken.None);

        result.Value.SessionId.Should().Be(here.Id);
        _sessions.Sessions.Should().ContainSingle().Which.Id.Should().Be(here.Id);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R44")]
    public async Task Given_AWrongCurrentPassword_When_Changing_Then_RemovesNoSession()
    {
        var other = AccountSession.Start(_student.Id, null, TestClock.MondayMorning().GetUtcNow().UtcDateTime).Value;
        _ = _sessions.AddAsync(other);

        await Handler.HandleAsync(new ChangePasswordCommand(_student.Id, "wrong-password", NewPassword), CancellationToken.None);

        _sessions.Sessions.Should().ContainSingle();
    }
}
