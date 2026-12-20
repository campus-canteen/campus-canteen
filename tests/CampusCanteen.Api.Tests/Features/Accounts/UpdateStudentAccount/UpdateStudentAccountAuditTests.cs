using CampusCanteen.Api.Features.Accounts.UpdateStudentAccount;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Audit;

namespace CampusCanteen.Api.Tests.Features.Accounts.UpdateStudentAccount;

[Trait("Rule", "R45")]
public sealed class UpdateStudentAccountAuditTests
{
    private readonly Account _student = AccountBuilder.With("ana.pop@info.uaic.ro");
    private readonly FakeAuditLogRepository _audit = new();

    private UpdateStudentAccountHandler Handler =>
        new(new FakeAccountRepository(_student), new FakeAccountSessionRepository(), TestAudit.Trail(_audit), new FakeUnitOfWork());

    [Fact]
    public async Task Given_AnActiveStudent_When_Deactivating_Then_RecordsTheStudentById()
    {
        await Handler.HandleAsync(Command(isActive: false), CancellationToken.None);

        var entry = _audit.Entries.Should().ContainSingle().Subject;
        entry.Action.Should().Be(AuditAction.StudentDeactivated);
        entry.TargetId.Should().Be(_student.Id);
        entry.TargetLabel.Should().BeNull();
    }

    [Fact]
    public async Task Given_ADeactivatedStudent_When_Reactivating_Then_RecordsTheReactivation()
    {
        _student.SetStudentActive(false);

        await Handler.HandleAsync(Command(isActive: true), CancellationToken.None);

        _audit.Entries.Should().ContainSingle().Which.Action.Should().Be(AuditAction.StudentReactivated);
    }

    [Fact]
    public async Task Given_AnActiveStudent_When_ActivatingAgain_Then_RecordsNothing()
    {
        await Handler.HandleAsync(Command(isActive: true), CancellationToken.None);

        _audit.Entries.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_NoState_When_Updating_Then_RecordsNothing()
    {
        await Handler.HandleAsync(Command(isActive: null), CancellationToken.None);

        _audit.Entries.Should().BeEmpty();
    }

    private UpdateStudentAccountCommand Command(bool? isActive) => new(_student.Id, isActive) { ByAccountId = TestAudit.Actor };
}
