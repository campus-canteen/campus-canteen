using CampusCanteen.Api.Features.Accounts.CreateStaffAccount;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Audit;

namespace CampusCanteen.Api.Tests.Features.Accounts.CreateStaffAccount;

[Trait("Rule", "R45")]
public sealed class CreateStaffAccountAuditTests
{
    private readonly FakeAccountRepository _accounts = new(AccountBuilder.With("ana@student.example"));
    private readonly FakeAuditLogRepository _audit = new();

    private CreateStaffAccountHandler Handler => new(_accounts, new FakePasswordHasher(), TestAudit.Trail(_audit), new FakeUnitOfWork());

    [Fact]
    public async Task Given_ANewStaffAccount_When_Creating_Then_RecordsItsRoleAndNeverItsPassword()
    {
        var result = await Handler.HandleAsync(Command("cook@canteen.example"), CancellationToken.None);

        var entry = _audit.Entries.Should().ContainSingle().Subject;
        entry.Action.Should().Be(AuditAction.StaffCreated);
        entry.TargetId.Should().Be(result.Value.Id);
        entry.Role.Should().Be(AccountRole.CounterStaff);
        entry.IsActive.Should().BeTrue();
        entry.TargetLabel.Should().BeNull();
    }

    [Fact]
    public async Task Given_AnEmailTaken_When_Creating_Then_RecordsNothing()
    {
        await Handler.HandleAsync(Command("ana@student.example"), CancellationToken.None);

        _audit.Entries.Should().BeEmpty();
    }

    private static CreateStaffAccountCommand Command(string email) =>
        new(email, "Ion Cook", "first-password", "CounterStaff") { ByAccountId = TestAudit.Actor };
}
