using CampusCanteen.Api.Features.Accounts.UpdateStudentAccount;
using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.Tests.Features.Accounts.UpdateStudentAccount;

public class UpdateStudentAccountHandlerTests
{
    private readonly Account _student = AccountBuilder.With("ana@info.uaic.ro");
    private readonly Account _manager = AccountBuilder.With("manager@canteen.example", AccountRole.Manager);
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeAuditLogRepository _audit = new();
    private readonly FakeAccountSessionRepository _sessions = new();
    private readonly FakeAccountRepository _accounts;

    public UpdateStudentAccountHandlerTests() => _accounts = new(_student, _manager);

    private UpdateStudentAccountHandler Handler => new(_accounts, _sessions, TestAudit.Trail(_audit), _unitOfWork);

    [Fact]
    [Trait("Rule", "R18")]
    public async Task Given_AStudent_When_Deactivating_Then_ItCanNoLongerSignInAndSavesOnce()
    {
        var result = await Handler.HandleAsync(new UpdateStudentAccountCommand(_student.Id, false) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Value.IsActive.Should().BeFalse();
        _student.IsActive.Should().BeFalse();
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R18")]
    public async Task Given_ADeactivatedStudent_When_Reactivating_Then_ItIsActive()
    {
        _student.SetStudentActive(false);

        var result = await Handler.HandleAsync(new UpdateStudentAccountCommand(_student.Id, true) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Value.IsActive.Should().BeTrue();
    }

    [Fact]
    [Trait("Rule", "R18")]
    public async Task Given_NoIsActiveAndAnUnknownId_When_Updating_Then_ReturnsIsActiveRequiredFirst()
    {
        var result = await Handler.HandleAsync(new UpdateStudentAccountCommand(Guid.CreateVersion7(), null) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Error.Code.Should().Be("Account.IsActiveRequired");
    }

    [Fact]
    [Trait("Rule", "R18")]
    public async Task Given_AManager_When_Deactivating_Then_ReturnsNotFoundAndChangesNothing()
    {
        var result = await Handler.HandleAsync(new UpdateStudentAccountCommand(_manager.Id, false) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Error.Code.Should().Be("Account.NotFound");
        _manager.IsActive.Should().BeTrue();
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_AnUnknownId_When_Updating_Then_ReturnsNotFound()
    {
        var result = await Handler.HandleAsync(new UpdateStudentAccountCommand(Guid.CreateVersion7(), false) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Error.Code.Should().Be("Account.NotFound");
    }

    [Fact]
    public async Task Given_TheAccountDeletedBeforeTheUpdate_When_Updating_Then_ReturnsTheStoresError()
    {
        _accounts.NextUpdateError = AccountErrors.NotFound(_student.Id);

        var result = await Handler.HandleAsync(new UpdateStudentAccountCommand(_student.Id, false) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Error.Code.Should().Be("Account.NotFound");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_TheSaveFails_When_Updating_Then_ReturnsItsError()
    {
        _unitOfWork.NextSaveError = ConcurrencyErrors.Conflict;

        var result = await Handler.HandleAsync(new UpdateStudentAccountCommand(_student.Id, false) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Error.Should().Be(ConcurrencyErrors.Conflict);
    }

    [Fact]
    [Trait("Rule", "R44")]
    public async Task Given_AStudentWithASession_When_Deactivating_Then_RemovesIt()
    {
        _ = _sessions.AddAsync(AccountSession.Start(_student.Id, null, TestClock.MondayMorning().GetUtcNow().UtcDateTime).Value);

        await Handler.HandleAsync(new UpdateStudentAccountCommand(_student.Id, false) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        _sessions.Sessions.Should().BeEmpty();
    }

    [Fact]
    [Trait("Rule", "R44")]
    public async Task Given_AStudentWithASession_When_Reactivating_Then_KeepsIt()
    {
        _ = _sessions.AddAsync(AccountSession.Start(_student.Id, null, TestClock.MondayMorning().GetUtcNow().UtcDateTime).Value);

        await Handler.HandleAsync(new UpdateStudentAccountCommand(_student.Id, true) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        _sessions.Sessions.Should().ContainSingle();
    }
}
