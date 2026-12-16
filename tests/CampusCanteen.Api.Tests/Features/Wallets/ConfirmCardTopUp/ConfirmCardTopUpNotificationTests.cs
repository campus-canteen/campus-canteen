using CampusCanteen.Api.Features.Wallets.ConfirmCardTopUp;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Notifications;
using CampusCanteen.Domain.Wallets;

using Microsoft.Extensions.Logging.Abstractions;

namespace CampusCanteen.Api.Tests.Features.Wallets.ConfirmCardTopUp;

[Trait("Rule", "R39")]
public sealed class ConfirmCardTopUpNotificationTests
{
    private static readonly ConfirmCardTopUpCommand Command = new("{\"id\":\"evt_1\"}", "t=1,v1=abc");

    private readonly TestClock _clock = TestClock.MondayMorning();
    private readonly Account _student = AccountBuilder.With("ana.pop@info.uaic.ro");
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeNotificationRepository _notifications = new();
    private readonly FakeWalletRepository _wallets = new();

    [Fact]
    public async Task Given_ACreditedCheckout_When_Confirming_Then_TellsTheStudentTheAmountInTheSameSave()
    {
        await CreateHandler().HandleAsync(Command, CancellationToken.None);

        _notifications.Notifications.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            AccountId = _student.Id,
            Kind = NotificationKind.TopUpCredited,
            Amount = (decimal?)50m,
        });
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_ACheckoutCreditedBefore_When_ConfirmedAgain_Then_TellsNothingNew()
    {
        var handler = CreateHandler();
        await handler.HandleAsync(Command, CancellationToken.None);

        var again = await handler.HandleAsync(Command, CancellationToken.None);

        again.Value.Outcome.Should().Be("AlreadyCredited");
        _notifications.Notifications.Should().ContainSingle();
    }

    private ConfirmCardTopUpHandler CreateHandler() =>
        new(
            new ScriptedPaymentProvider { Event = new PaymentEvent(new PaidTopUp("cs_test_1", _student.Id, 50m)) },
            new FakeAccountRepository(_student),
            _wallets,
            _notifications,
            _unitOfWork,
            _clock.ToCanteenClock(),
            NullLogger<ConfirmCardTopUpHandler>.Instance);
}
