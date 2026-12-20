using CampusCanteen.Api.Features.Accounts.ResetStaffPassword;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Audit;

namespace CampusCanteen.Api.Tests.Features.Accounts.ResetStaffPassword;

[Trait("Rule", "R45")]
public sealed class ResetStaffPasswordAuditTests
{
    private readonly Account _counter = AccountBuilder.With("counter@canteen.example", AccountRole.CounterStaff);
    private readonly FakeAuditLogRepository _audit = new();

    private ResetStaffPasswordHandler Handler =>
        new(new FakeAccountRepository(_counter), new FakeAccountSessionRepository(), new FakePasswordHasher(), TestAudit.Trail(_audit), new FakeUnitOfWork());

    [Fact]
    public async Task Given_AStaffAccount_When_ResettingItsPassword_Then_RecordsTheResetAndNoValue()
    {
        await Handler.HandleAsync(new ResetStaffPasswordCommand(_counter.Id, "a-new-password") { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        var entry = _audit.Entries.Should().ContainSingle().Subject;
        entry.Action.Should().Be(AuditAction.StaffPasswordReset);
        entry.TargetId.Should().Be(_counter.Id);
        entry.TargetLabel.Should().BeNull();
        entry.Role.Should().BeNull();
    }

    [Fact]
    public async Task Given_APasswordTooShort_When_Resetting_Then_RecordsNothing()
    {
        await Handler.HandleAsync(new ResetStaffPasswordCommand(_counter.Id, "short") { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        _audit.Entries.Should().BeEmpty();
    }
}
