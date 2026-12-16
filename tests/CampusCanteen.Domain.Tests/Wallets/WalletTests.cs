using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Domain.Tests.Wallets;

[Trait("Decision", "D66")]
public class WalletTests
{
    private static readonly Guid Student = Guid.Parse("01a10000-0000-7000-8000-0000000000aa");
    private static readonly Guid Counter = Guid.Parse("01a10000-0000-7000-8000-0000000000cc");
    private static readonly Guid OrderId = Guid.Parse("01a10000-0000-7000-8000-000000000011");
    private static readonly Guid OtherOrder = Guid.Parse("01a10000-0000-7000-8000-000000000012");
    private static readonly DateTime Now = new(2026, 11, 2, 7, 30, 0, DateTimeKind.Utc);

    [Fact]
    public void Given_AStudent_When_Opening_Then_ReturnsAnEmptyWalletOfTheStudent()
    {
        var wallet = Wallet.Open(Student);

        wallet.Id.Version.Should().Be(7);
        wallet.StudentId.Should().Be(Student);
        wallet.Entries.Should().BeEmpty();
        wallet.Balance.Should().Be(0m);
    }

    [Fact]
    public void Given_NoStudent_When_Opening_Then_Throws()
    {
        var open = () => Wallet.Open(Guid.Empty);

        open.Should().Throw<ArgumentException>().WithParameterName("studentId");
    }

    [Fact]
    [Trait("Decision", "D67")]
    public void Given_APaidCheckout_When_ToppingUpByCard_Then_AddsAnEntryKeyedByTheCheckoutAndNoStaffAccount()
    {
        var wallet = Wallet.Open(Student);

        var result = wallet.TopUpByCard(50m, " cs_test_1 ", Now);

        result.IsSuccess.Should().BeTrue();
        wallet.Balance.Should().Be(50m);
        var entry = wallet.Entries.Single();
        entry.Kind.Should().Be(WalletEntryKind.TopUp);
        entry.Reference.Should().Be("card:cs_test_1");
        entry.ByAccountId.Should().BeNull();
        entry.OrderId.Should().BeNull();
        entry.CreatedAtUtc.Should().Be(Now);
    }

    [Fact]
    [Trait("Decision", "D67")]
    public void Given_ACheckoutAlreadyCredited_When_ToppingUpByCardAgain_Then_IsRefusedAndOnlyAnotherCheckoutAdds()
    {
        var wallet = Wallet.Open(Student);
        wallet.TopUpByCard(50m, "cs_test_1", Now);

        var again = wallet.TopUpByCard(50m, "cs_test_1", Now);
        var another = wallet.TopUpByCard(10m, "cs_test_2", Now);

        again.Error.Code.Should().Be("Wallet.CardTopUpAlreadyCredited");
        another.IsSuccess.Should().BeTrue();
        wallet.Balance.Should().Be(60m);
    }

    [Theory]
    [Trait("Decision", "D67")]
    [InlineData(0, "cs_test_1", "Wallet.InvalidAmount")]
    [InlineData(-5, "cs_test_1", "Wallet.InvalidAmount")]
    [InlineData(50, " ", "Wallet.ReferenceRequired")]
    public void Given_NoAmountOrNoCheckout_When_ToppingUpByCard_Then_IsRefusedAndAddsNothing(int amount, string sessionId, string code)
    {
        var wallet = Wallet.Open(Student);

        var result = wallet.TopUpByCard(amount, sessionId, Now);

        result.Error.Code.Should().Be(code);
        wallet.Entries.Should().BeEmpty();
    }

    [Fact]
    public void Given_AnAmount_When_ToppingUp_Then_AddsAPositiveEntryByTheStaffAccount()
    {
        var wallet = Wallet.Open(Student);

        var result = wallet.TopUp(50.004m, " counter:1 ", Counter, Now);

        result.IsSuccess.Should().BeTrue();
        wallet.Balance.Should().Be(50m);
        var entry = wallet.Entries.Single();
        entry.Kind.Should().Be(WalletEntryKind.TopUp);
        entry.Amount.Should().Be(50m);
        entry.Reference.Should().Be("counter:1");
        entry.ByAccountId.Should().Be(Counter);
        entry.OrderId.Should().BeNull();
        entry.CreatedAtUtc.Should().Be(Now);
        entry.Id.Version.Should().Be(7);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(0.004)]
    public void Given_NoMoney_When_ToppingUp_Then_ReturnsInvalidAmount(decimal amount)
    {
        var wallet = Wallet.Open(Student);

        var result = wallet.TopUp(amount, "counter:1", Counter, Now);

        result.Error.Code.Should().Be("Wallet.InvalidAmount");
        wallet.Entries.Should().BeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Given_NoReference_When_ToppingUp_Then_ReturnsReferenceRequired(string reference)
    {
        var wallet = Wallet.Open(Student);

        var result = wallet.TopUp(10m, reference, Counter, Now);

        result.Error.Code.Should().Be("Wallet.ReferenceRequired");
        wallet.Entries.Should().BeEmpty();
    }

    [Fact]
    public void Given_EnoughMoney_When_Charging_Then_AddsANegativeEntryForTheOrder()
    {
        var wallet = Holding(30m);

        var result = wallet.Charge(OrderId, 12.5m, Now);

        result.IsSuccess.Should().BeTrue();
        wallet.Balance.Should().Be(17.5m);
        wallet.ChargedFor(OrderId).Should().Be(12.5m);
        var entry = wallet.Entries[^1];
        entry.Kind.Should().Be(WalletEntryKind.Charge);
        entry.Amount.Should().Be(-12.5m);
        entry.OrderId.Should().Be(OrderId);
        entry.ByAccountId.Should().BeNull();
        entry.Reference.Should().Be($"order:{OrderId}:1");
    }

    [Fact]
    public void Given_ExactlyTheBalance_When_Charging_Then_LeavesTheWalletAtZero()
    {
        var wallet = Holding(20m);

        var result = wallet.Charge(OrderId, 20m, Now);

        result.IsSuccess.Should().BeTrue();
        wallet.Balance.Should().Be(0m);
    }

    [Fact]
    public void Given_LessThanTheAmount_When_Charging_Then_ReturnsInsufficientFundsAndAddsNothing()
    {
        var wallet = Holding(19.99m);

        var result = wallet.Charge(OrderId, 20m, Now);

        result.Error.Code.Should().Be("Wallet.InsufficientFunds");
        result.Error.Message.Should().Contain("19.99").And.Contain("20.00");
        wallet.Balance.Should().Be(19.99m);
        wallet.Entries.Should().ContainSingle();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Given_NoMoney_When_Charging_Then_ReturnsInvalidAmount(decimal amount)
    {
        var wallet = Holding(10m);

        var result = wallet.CanCharge(amount);

        result.Error.Code.Should().Be("Wallet.InvalidAmount");
    }

    [Fact]
    public void Given_TwoMovesOfOneOrder_When_Recording_Then_EachGetsItsOwnReference()
    {
        var wallet = Holding(50m);

        wallet.Charge(OrderId, 10m, Now);
        wallet.Charge(OrderId, 5m, Now);
        wallet.Refund(OrderId, 3m, Now);

        wallet.Entries.Skip(1).Select(entry => entry.Reference).Should().Equal(
            $"order:{OrderId}:1", $"order:{OrderId}:2", $"order:{OrderId}:3");
        wallet.ChargedFor(OrderId).Should().Be(12m);
    }

    [Fact]
    public void Given_PartOfACharge_When_Refunding_Then_AddsAPositiveEntryForTheOrder()
    {
        var wallet = Charged(30m, 20m);

        var result = wallet.Refund(OrderId, 5m, Now);

        result.IsSuccess.Should().BeTrue();
        wallet.Balance.Should().Be(15m);
        wallet.Entries[^1].Kind.Should().Be(WalletEntryKind.Refund);
        wallet.Entries[^1].Amount.Should().Be(5m);
    }

    [Fact]
    public void Given_MoreThanTheCharge_When_Refunding_Then_ReturnsRefundTooLarge()
    {
        var wallet = Charged(30m, 20m);
        wallet.Charge(OtherOrder, 5m, Now);

        var result = wallet.Refund(OrderId, 20.01m, Now);

        result.Error.Code.Should().Be("Wallet.RefundTooLarge");
        wallet.Balance.Should().Be(5m);
    }

    [Fact]
    public void Given_NoMoney_When_Refunding_Then_ReturnsInvalidAmount()
    {
        var wallet = Charged(30m, 20m);

        var result = wallet.Refund(OrderId, 0m, Now);

        result.Error.Code.Should().Be("Wallet.InvalidAmount");
    }

    [Fact]
    public void Given_AChargedOrder_When_RefundingAll_Then_GivesBackWhatIsStillCharged()
    {
        var wallet = Charged(30m, 20m);
        wallet.Refund(OrderId, 4m, Now);

        wallet.RefundAll(OrderId, Now);

        wallet.Balance.Should().Be(30m);
        wallet.ChargedFor(OrderId).Should().Be(0m);
        wallet.Entries[^1].Amount.Should().Be(16m);
    }

    [Fact]
    public void Given_AnOrderNeverCharged_When_RefundingAll_Then_AddsNothing()
    {
        var wallet = Holding(30m);

        wallet.RefundAll(OrderId, Now);

        wallet.Entries.Should().ContainSingle();
    }

    [Fact]
    public void Given_Money_When_PayingOut_Then_LeavesTheWalletAtZero()
    {
        var wallet = Charged(30m, 12m);

        var result = wallet.PayOut(Counter, Now);

        result.IsSuccess.Should().BeTrue();
        wallet.Balance.Should().Be(0m);
        var entry = wallet.Entries[^1];
        entry.Kind.Should().Be(WalletEntryKind.Payout);
        entry.Amount.Should().Be(-18m);
        entry.ByAccountId.Should().Be(Counter);
        entry.Reference.Should().StartWith("payout:");
    }

    [Fact]
    public void Given_AnEmptyWallet_When_PayingOut_Then_ReturnsEmpty()
    {
        var wallet = Wallet.Open(Student);

        var result = wallet.PayOut(Counter, Now);

        result.Error.Code.Should().Be("Wallet.Empty");
        wallet.Entries.Should().BeEmpty();
    }

    [Fact]
    public void Given_ALocalInstant_When_MovingMoney_Then_Throws()
    {
        var wallet = Holding(30m);
        var local = DateTime.SpecifyKind(Now, DateTimeKind.Local);

        wallet.Invoking(w => w.Charge(OrderId, 1m, local)).Should().Throw<ArgumentException>();
        wallet.Invoking(w => w.Refund(OrderId, 1m, local)).Should().Throw<ArgumentException>();
        wallet.Invoking(w => w.RefundAll(OrderId, local)).Should().Throw<ArgumentException>();
        wallet.Invoking(w => w.TopUp(1m, "r", Counter, local)).Should().Throw<ArgumentException>();
        wallet.Invoking(w => w.PayOut(Counter, local)).Should().Throw<ArgumentException>();
    }

    private static Wallet Holding(decimal balance)
    {
        var wallet = Wallet.Open(Student);
        wallet.TopUp(balance, $"counter:{Guid.CreateVersion7()}", Counter, Now);
        return wallet;
    }

    private static Wallet Charged(decimal balance, decimal charge)
    {
        var wallet = Holding(balance);
        wallet.Charge(OrderId, charge, Now);
        return wallet;
    }

    [Fact]
    public void Given_ExactlyWhatIsCharged_When_Refunding_Then_Succeeds()
    {
        var wallet = Charged(30m, 20m);

        var result = wallet.Refund(OrderId, 20m, Now);

        result.IsSuccess.Should().BeTrue();
        wallet.ChargedFor(OrderId).Should().Be(0m);
    }

    [Fact]
    public void Given_ALocalInstant_When_ToppingUpByCard_Then_Throws()
    {
        var wallet = Wallet.Open(Student);
        var local = DateTime.SpecifyKind(Now, DateTimeKind.Local);

        var topUp = () => wallet.TopUpByCard(50m, "cs_test_1", local);

        topUp.Should().Throw<ArgumentException>();
    }
}
