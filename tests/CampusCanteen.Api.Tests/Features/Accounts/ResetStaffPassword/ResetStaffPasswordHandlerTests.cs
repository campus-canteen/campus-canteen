using CampusCanteen.Api.Features.Accounts.ResetStaffPassword;
using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.Tests.Features.Accounts.ResetStaffPassword;

public class ResetStaffPasswordHandlerTests
{
    private const string NewPassword = "a-new-password";

    private readonly Account _counter = AccountBuilder.With("counter@canteen.example", AccountRole.CounterStaff);
    private readonly Account _student = AccountBuilder.With("ana@info.uaic.ro");
    private readonly Account _admin = AccountBuilder.With("admin@canteen.example", AccountRole.Administrator);
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeAuditLogRepository _audit = new();
    private readonly FakeAccountSessionRepository _sessions = new();
    private readonly FakeAccountRepository _accounts;

    public ResetStaffPasswordHandlerTests() => _accounts = new(_counter, _student, _admin);

    private ResetStaffPasswordHandler Handler => new(_accounts, _sessions, new FakePasswordHasher(), TestAudit.Trail(_audit), _unitOfWork);

    [Fact]
    [Trait("Rule", "R26")]
    public async Task Given_AStaffAccount_When_ResettingItsPassword_Then_SetsItWithANewStampAndSavesOnce()
    {
        var stamp = _counter.SecurityStamp;

        var result = await Handler.HandleAsync(new ResetStaffPasswordCommand(_counter.Id, NewPassword) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _counter.PasswordHash.Should().Be(FakePasswordHasher.Prefix + NewPassword);
        _counter.SecurityStamp.Should().NotBe(stamp);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Theory]
    [Trait("Rule", "R18")]
    [InlineData("ana@info.uaic.ro")]
    [InlineData("admin@canteen.example")]
    public async Task Given_AnAccountThatIsNotStaff_When_ResettingItsPassword_Then_ReturnsNotFoundAndSavesNothing(string email)
    {
        var account = _accounts.Accounts.Single(a => a.Email == email);

        var result = await Handler.HandleAsync(new ResetStaffPasswordCommand(account.Id, NewPassword) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Error.Code.Should().Be("Account.NotFound");
        account.PasswordHash.Should().Be(FakePasswordHasher.Prefix + AccountBuilder.Password);
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R18")]
    public async Task Given_AnUnknownId_When_ResettingAPassword_Then_ReturnsNotFound()
    {
        var result = await Handler.HandleAsync(new ResetStaffPasswordCommand(Guid.CreateVersion7(), NewPassword) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Error.Code.Should().Be("Account.NotFound");
    }

    [Theory]
    [Trait("Rule", "R15")]
    [InlineData(null, "Account.PasswordTooShort")]
    [InlineData("short", "Account.PasswordTooShort")]
    public async Task Given_APasswordR15Refuses_When_Resetting_Then_ReturnsItsErrorWhateverIsStored(string? password, string code)
    {
        var result = await Handler.HandleAsync(new ResetStaffPasswordCommand(Guid.CreateVersion7(), password) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Error.Code.Should().Be(code);
    }

    [Fact]
    public async Task Given_TheUpdateFails_When_Resetting_Then_ReturnsItsErrorAndSavesNothing()
    {
        _accounts.NextUpdateError = AccountErrors.NotFound(_counter.Id);

        var result = await Handler.HandleAsync(new ResetStaffPasswordCommand(_counter.Id, NewPassword) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Error.Code.Should().Be("Account.NotFound");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R44")]
    public async Task Given_AStaffAccountWithSessions_When_ResettingItsPassword_Then_RemovesEveryOneOfThem()
    {
        var now = TestClock.MondayMorning().GetUtcNow().UtcDateTime;
        _ = _sessions.AddAsync(AccountSession.Start(_counter.Id, null, now).Value);
        _ = _sessions.AddAsync(AccountSession.Start(_admin.Id, null, now).Value);

        await Handler.HandleAsync(new ResetStaffPasswordCommand(_counter.Id, NewPassword) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        _sessions.Sessions.Should().ContainSingle().Which.AccountId.Should().Be(_admin.Id);
    }
}
