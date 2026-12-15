using CampusCanteen.Api.Features.Wallets.ConfirmCardTopUp;
using CampusCanteen.Domain.Wallets;

using Microsoft.Extensions.Logging;

namespace CampusCanteen.Api.Tests.Features.Wallets.ConfirmCardTopUp;

/// <summary>R35 (D67): money paid that nobody can be credited with is said in the log as an error, never lost silently.</summary>
[Trait("Rule", "R35")]
public sealed class ConfirmCardTopUpLogTests
{
    private static readonly ConfirmCardTopUpCommand Command = new("{\"id\":\"evt_1\"}", "t=1,v1=abc");

    [Fact]
    public async Task Given_ACheckoutOfNoStudent_When_Confirming_Then_LogsAnErrorNamingTheCheckoutAndTheStudent()
    {
        var studentId = Guid.CreateVersion7();
        var logger = new RecordingLogger<ConfirmCardTopUpHandler>();
        var handler = new ConfirmCardTopUpHandler(
            new ScriptedPaymentProvider { Event = new PaymentEvent(new PaidTopUp("cs_test_9", studentId, 50m)) },
            new FakeAccountRepository(),
            new FakeWalletRepository(),
            new FakeNotificationRepository(),
            new FakeUnitOfWork(),
            TestClock.MondayMorning().ToCanteenClock(),
            logger);

        var result = await handler.HandleAsync(Command, CancellationToken.None);

        result.Value.Outcome.Should().Be("Ignored");
        logger.Messages.Should().ContainSingle().Which.Should().Be(
            (LogLevel.Error, $"Checkout cs_test_9 is paid but no student {studentId} exists: nothing was credited (D67)."));
    }
}
