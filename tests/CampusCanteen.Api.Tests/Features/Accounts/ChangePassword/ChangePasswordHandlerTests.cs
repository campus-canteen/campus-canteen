using CampusCanteen.Api.Features.Accounts.ChangePassword;
using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.Tests.Features.Accounts.ChangePassword;

public class ChangePasswordHandlerTests
{
    private const string NewPassword = "a-new-password";

    private readonly Account _student = AccountBuilder.With("ana@info.uaic.ro");
    private readonly Account _admin = AccountBuilder.With("admin@canteen.example", AccountRole.Administrator);
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeAccountRepository _accounts;

    public ChangePasswordHandlerTests() => _accounts = new(_student, _admin);

    private ChangePasswordHandler Handler => new(_accounts, new FakePasswordHasher(), _unitOfWork);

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
}
