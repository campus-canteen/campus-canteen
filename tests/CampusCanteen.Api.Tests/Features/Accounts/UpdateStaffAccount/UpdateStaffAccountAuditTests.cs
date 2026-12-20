using CampusCanteen.Api.Features.Accounts.UpdateStaffAccount;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Audit;

namespace CampusCanteen.Api.Tests.Features.Accounts.UpdateStaffAccount;

[Trait("Rule", "R45")]
public sealed class UpdateStaffAccountAuditTests
{
    private readonly Account _manager = AccountBuilder.With("manager@canteen.example", AccountRole.Manager);
    private readonly FakeAuditLogRepository _audit = new();

    private UpdateStaffAccountHandler Handler =>
        new(new FakeAccountRepository(_manager), new FakeAccountSessionRepository(), TestAudit.Trail(_audit), new FakeUnitOfWork());

    [Theory]
    [InlineData("CounterStaff", null, AccountRole.CounterStaff, true)]
    [InlineData(null, false, AccountRole.Manager, false)]
    [InlineData("CounterStaff", false, AccountRole.CounterStaff, false)]
    public async Task Given_ARoleOrStateChanged_When_Updating_Then_RecordsTheNewOnes(
        string? role, bool? isActive, AccountRole newRole, bool nowActive)
    {
        await Handler.HandleAsync(new UpdateStaffAccountCommand(_manager.Id, role, isActive) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        var entry = _audit.Entries.Should().ContainSingle().Subject;
        entry.Action.Should().Be(AuditAction.StaffChanged);
        entry.ActorId.Should().Be(TestAudit.Actor);
        entry.TargetId.Should().Be(_manager.Id);
        entry.Role.Should().Be(newRole);
        entry.IsActive.Should().Be(nowActive);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("Manager", true)]
    public async Task Given_NothingChanged_When_Updating_Then_RecordsNothing(string? role, bool? isActive)
    {
        await Handler.HandleAsync(new UpdateStaffAccountCommand(_manager.Id, role, isActive) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        _audit.Entries.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_AnUnknownAccount_When_Updating_Then_RecordsNothing()
    {
        await Handler.HandleAsync(new UpdateStaffAccountCommand(Guid.CreateVersion7(), "CounterStaff", null) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        _audit.Entries.Should().BeEmpty();
    }
}
