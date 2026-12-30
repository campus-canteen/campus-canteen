using CampusCanteen.Api.Features.Wallets.StartCardTopUp;
using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.Tests.Features.Wallets.StartCardTopUp;

[Trait("Decision", "D67")]
public sealed class StartCardTopUpHandlerTests
{
    private readonly Guid _studentId = Guid.CreateVersion7();

    [Fact]
    public async Task Given_AnAmountInRange_When_Starting_Then_OpensACheckoutForTheStudentAndReturnsWhatItsCardFieldsNeed()
    {
        var payments = new ScriptedPaymentProvider();

        var result = await new StartCardTopUpHandler(payments).HandleAsync(new StartCardTopUpCommand(_studentId, 50.50m), CancellationToken.None);

        result.Value.Should().Be(new StartCardTopUpResponse("cs_test_1_secret", "pk_test_1"));
        payments.Started.Should().Equal(new CardTopUp(_studentId, 50.50m));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(9.99)]
    [InlineData(500.01)]
    [InlineData(10.005)]
    public async Task Given_AnAmountOutOfRange_When_Starting_Then_ReturnsInvalidTopUpAndOpensNoCheckout(double? amount)
    {
        var payments = new ScriptedPaymentProvider();

        var result = await new StartCardTopUpHandler(payments).HandleAsync(new StartCardTopUpCommand(_studentId, (decimal?)amount), CancellationToken.None);

        result.Error.Code.Should().Be("Wallet.InvalidTopUp");
        payments.Started.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_TheProviderUnavailable_When_Starting_Then_ReturnsItsError()
    {
        var payments = new ScriptedPaymentProvider { Checkout = PaymentErrors.Unavailable };

        var result = await new StartCardTopUpHandler(payments).HandleAsync(new StartCardTopUpCommand(_studentId, 50m), CancellationToken.None);

        result.Error.Code.Should().Be("Payment.Unavailable");
    }
}
