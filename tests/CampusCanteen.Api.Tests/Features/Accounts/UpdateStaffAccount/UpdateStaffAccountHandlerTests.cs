using CampusCanteen.Api.Features.Accounts.UpdateStaffAccount;
using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.Tests.Features.Accounts.UpdateStaffAccount;

public class UpdateStaffAccountHandlerTests
{
    private readonly Account _manager = AccountBuilder.With("manager@canteen.example", AccountRole.Manager);
    private readonly Account _student = AccountBuilder.With("ana@student.example");
    private readonly Account _admin = AccountBuilder.With("admin@canteen.example", AccountRole.Administrator);
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeAuditLogRepository _audit = new();
    private readonly FakeAccountSessionRepository _sessions = new();
    private readonly FakeAccountRepository _accounts;

    public UpdateStaffAccountHandlerTests() => _accounts = new(_manager, _student, _admin);

    private UpdateStaffAccountHandler Handler => new(_accounts, _sessions, TestAudit.Trail(_audit), _unitOfWork);

    [Fact]
    [Trait("Rule", "R18")]
    public async Task Given_AManager_When_MovingToCounterStaffAndDeactivating_Then_ChangesBothAndSavesOnce()
    {
        var result = await Handler.HandleAsync(new UpdateStaffAccountCommand(_manager.Id, "CounterStaff", false) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Value.Role.Should().Be("CounterStaff");
        result.Value.IsActive.Should().BeFalse();
        _manager.Role.Should().Be(AccountRole.CounterStaff);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R18")]
    public async Task Given_NoFields_When_Updating_Then_KeepsEverything()
    {
        var result = await Handler.HandleAsync(new UpdateStaffAccountCommand(_manager.Id, null, null) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Value.Role.Should().Be("Manager");
        result.Value.IsActive.Should().BeTrue();
    }

    [Theory]
    [Trait("Rule", "R18")]
    [InlineData("Student")]
    [InlineData("Administrator")]
    [InlineData("")]
    public async Task Given_ARoleThatIsNotStaff_When_Updating_Then_ReturnsRoleNotStaffAndChangesNothing(string role)
    {
        var result = await Handler.HandleAsync(new UpdateStaffAccountCommand(_manager.Id, role, false) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Error.Code.Should().Be("Account.RoleNotStaff");
        _manager.IsActive.Should().BeTrue();
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_ABadRoleAndAnUnknownId_When_Updating_Then_ReturnsRoleNotStaffFirst()
    {
        var result = await Handler.HandleAsync(new UpdateStaffAccountCommand(Guid.CreateVersion7(), "Student", null) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Error.Code.Should().Be("Account.RoleNotStaff");
    }

    [Fact]
    public async Task Given_AnUnknownId_When_Updating_Then_ReturnsNotFound()
    {
        var result = await Handler.HandleAsync(new UpdateStaffAccountCommand(Guid.CreateVersion7(), null, false) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Error.Code.Should().Be("Account.NotFound");
    }

    [Fact]
    [Trait("Rule", "R18")]
    public async Task Given_AStudent_When_Updating_Then_ReturnsNotFoundAndChangesNothing()
    {
        var result = await Handler.HandleAsync(new UpdateStaffAccountCommand(_student.Id, "Manager", false) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Error.Code.Should().Be("Account.NotFound");
        _student.Role.Should().Be(AccountRole.Student);
        _student.IsActive.Should().BeTrue();
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R18")]
    public async Task Given_AnAdministrator_When_Deactivating_Then_ReturnsNotFound()
    {
        var result = await Handler.HandleAsync(new UpdateStaffAccountCommand(_admin.Id, null, false) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Error.Code.Should().Be("Account.NotFound");
        _admin.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task Given_TheAccountWasDeletedMeanwhile_When_Updating_Then_ReturnsNotFoundAndSavesNothing()
    {
        _accounts.NextUpdateError = AccountErrors.NotFound(_manager.Id);

        var result = await Handler.HandleAsync(new UpdateStaffAccountCommand(_manager.Id, null, false) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Error.Code.Should().Be("Account.NotFound");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_TheSaveFails_When_Updating_Then_ReturnsTheSaveError()
    {
        _unitOfWork.NextSaveError = ConcurrencyErrors.Conflict;

        var result = await Handler.HandleAsync(new UpdateStaffAccountCommand(_manager.Id, null, false) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Error.Code.Should().Be("Concurrency.Conflict");
    }

    [Theory]
    [Trait("Rule", "R44")]
    [InlineData("CounterStaff", null)]
    [InlineData(null, false)]
    public async Task Given_ARoleChangeOrADeactivation_When_Updating_Then_RemovesTheAccountsSessions(string? role, bool? isActive)
    {
        _ = _sessions.AddAsync(AccountSession.Start(_manager.Id, null, TestClock.MondayMorning().GetUtcNow().UtcDateTime).Value);

        await Handler.HandleAsync(new UpdateStaffAccountCommand(_manager.Id, role, isActive) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        _sessions.Sessions.Should().BeEmpty();
    }

    [Theory]
    [Trait("Rule", "R44")]
    [InlineData("Manager", true)]
    [InlineData(null, null)]
    public async Task Given_TheSameRoleAndStillActive_When_Updating_Then_KeepsTheSessions(string? role, bool? isActive)
    {
        _ = _sessions.AddAsync(AccountSession.Start(_manager.Id, null, TestClock.MondayMorning().GetUtcNow().UtcDateTime).Value);

        await Handler.HandleAsync(new UpdateStaffAccountCommand(_manager.Id, role, isActive) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        _sessions.Sessions.Should().ContainSingle();
    }
}
