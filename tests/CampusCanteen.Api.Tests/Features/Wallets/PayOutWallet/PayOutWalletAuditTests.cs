using CampusCanteen.Api.Features.Wallets.PayOutWallet;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Audit;

namespace CampusCanteen.Api.Tests.Features.Wallets.PayOutWallet;

[Trait("Rule", "R45")]
public sealed class PayOutWalletAuditTests
{
    private readonly TestClock _clock = TestClock.MondayMorning();
    private readonly Account _student = AccountBuilder.With("ana.pop@info.uaic.ro");
    private readonly FakeAuditLogRepository _audit = new();

    [Fact]
    public async Task Given_AWalletHoldingMoney_When_PayingOut_Then_RecordsTheAmountPaidOut()
    {
        var handler = Handler(new FakeWalletRepository(WalletBuilder.Holding(_student.Id, 17.25m, _clock)));

        await handler.HandleAsync(new PayOutWalletCommand(TestAudit.Actor, "ana.pop@info.uaic.ro"), CancellationToken.None);

        var entry = _audit.Entries.Should().ContainSingle().Subject;
        entry.Action.Should().Be(AuditAction.WalletPaidOut);
        entry.TargetId.Should().Be(_student.Id);
        entry.Amount.Should().Be(17.25m);
    }

    [Fact]
    public async Task Given_NoWallet_When_PayingOut_Then_RecordsNothing()
    {
        await Handler(new FakeWalletRepository()).HandleAsync(new PayOutWalletCommand(TestAudit.Actor, "ana.pop@info.uaic.ro"), CancellationToken.None);

        _audit.Entries.Should().BeEmpty();
    }

    private PayOutWalletHandler Handler(FakeWalletRepository wallets) =>
        new(new FakeAccountRepository(_student), wallets, new FakeNotificationRepository(), TestAudit.Trail(_audit, _clock), new FakeUnitOfWork(), _clock.ToCanteenClock());
}
