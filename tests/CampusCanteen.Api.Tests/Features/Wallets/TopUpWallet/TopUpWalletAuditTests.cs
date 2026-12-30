using CampusCanteen.Api.Features.Wallets.TopUpWallet;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Audit;
using CampusCanteen.Domain.Common;

namespace CampusCanteen.Api.Tests.Features.Wallets.TopUpWallet;

[Trait("Rule", "R45")]
public sealed class TopUpWalletAuditTests
{
    private readonly TestClock _clock = TestClock.MondayMorning();
    private readonly Account _student = AccountBuilder.With("ana.pop@info.uaic.ro");
    private readonly FakeAuditLogRepository _audit = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    private TopUpWalletHandler Handler =>
        new(new FakeAccountRepository(_student), new FakeWalletRepository(), new FakeNotificationRepository(), TestAudit.Trail(_audit, _clock), _unitOfWork, _clock.ToCanteenClock());

    [Fact]
    public async Task Given_AStudent_When_ToppingUp_Then_RecordsTheCounterTheStudentAndTheAmount()
    {
        await Handler.HandleAsync(new TopUpWalletCommand(TestAudit.Actor, "ana.pop@info.uaic.ro", 25.50m), CancellationToken.None);

        var entry = _audit.Entries.Should().ContainSingle().Subject;
        entry.Action.Should().Be(AuditAction.WalletToppedUp);
        entry.ActorId.Should().Be(TestAudit.Actor);
        entry.TargetId.Should().Be(_student.Id);
        entry.Amount.Should().Be(25.50m);
    }

    [Fact]
    public async Task Given_ALostRace_When_ToppingUp_Then_TheRetryRecordsOnce()
    {
        _unitOfWork.NextSaveError = ConcurrencyErrors.Conflict;
        _unitOfWork.OnReset = _audit.Clear;

        await Handler.HandleAsync(new TopUpWalletCommand(TestAudit.Actor, "ana.pop@info.uaic.ro", 25.50m), CancellationToken.None);

        _audit.Entries.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_AnUnknownEmail_When_ToppingUp_Then_RecordsNothing()
    {
        await Handler.HandleAsync(new TopUpWalletCommand(TestAudit.Actor, "nobody@info.uaic.ro", 25.50m), CancellationToken.None);

        _audit.Entries.Should().BeEmpty();
    }
}
