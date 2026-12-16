using CampusCanteen.Api.Features.Orders.PlaceOrder;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.MenuItems;
using CampusCanteen.Domain.Orders;
using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.Tests.Features.Orders.PlaceOrder;

[Trait("Decision", "D66")]
public sealed class PlaceOrderPaymentTests
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    private readonly TestClock _clock = TestClock.MondayMorning();
    private readonly MenuItem _soup = MenuItemBuilder.Active("Soup");
    private readonly FakeOrderRepository _orders = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeWalletRepository _wallets = new();
    private readonly Guid _studentId = Guid.CreateVersion7();

    [Fact]
    public async Task Given_EnoughInTheWallet_When_PlacingAWalletOrder_Then_ChargesTheTotalInTheSameSave()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var wallet = await WalletHoldingAsync(25m);
        var handler = CreateHandler(menu);

        var result = await handler.HandleAsync(Command(quantity: 2, payment: "wallet"), CancellationToken.None);

        result.Value.Payment.Should().Be("Wallet");
        result.Value.Total.Should().Be(20m);
        result.Value.Lines.Should().Equal(new PlaceOrderLineResponse(_soup.Id, 2, 10m));
        _orders.Orders.Single().Payment.Should().Be(OrderPayment.Wallet);
        wallet.Balance.Should().Be(5m);
        wallet.ChargedFor(result.Value.Id).Should().Be(20m);
        _wallets.UpdateCount.Should().Be(1);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_NoMethod_When_PlacingOrder_Then_IsPaidAtTheCounterAndNoWalletIsRead()
    {
        var handler = CreateHandler(DailyMenuBuilder.On(Monday, _soup.Id));

        var result = await handler.HandleAsync(Command(), CancellationToken.None);

        result.Value.Payment.Should().Be("AtCounter");
        result.Value.Total.Should().Be(10m);
        _wallets.UpdateCount.Should().Be(0);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_LessThanTheTotal_When_PlacingAWalletOrder_Then_ReturnsInsufficientFundsBeforeReservingAnything()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var wallet = await WalletHoldingAsync(19.99m);
        var handler = CreateHandler(menu);

        var result = await handler.HandleAsync(Command(quantity: 2, payment: "Wallet"), CancellationToken.None);

        result.Error.Code.Should().Be("Wallet.InsufficientFunds");
        menu.Entries.Single().PortionsLeft.Should().Be(10);
        menu.Slots.Single().Booked.Should().Be(0);
        wallet.Balance.Should().Be(19.99m);
        _orders.Orders.Should().BeEmpty();
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_NoWallet_When_PlacingAWalletOrder_Then_ReturnsInsufficientFunds()
    {
        var handler = CreateHandler(DailyMenuBuilder.On(Monday, _soup.Id));

        var result = await handler.HandleAsync(Command(payment: "Wallet"), CancellationToken.None);

        result.Error.Code.Should().Be("Wallet.InsufficientFunds");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_AnUnknownMethodAndNoMenu_When_PlacingOrder_Then_ReturnsPaymentInvalidBeforeLookingForTheMenu()
    {
        var handler = CreateHandler();

        var result = await handler.HandleAsync(Command(payment: "Card"), CancellationToken.None);

        result.Error.Code.Should().Be("Order.PaymentInvalid");
    }

    [Fact]
    public async Task Given_TheWalletCannotBeMarked_When_PlacingAWalletOrder_Then_ReturnsTheErrorAndDoesNotSave()
    {
        await WalletHoldingAsync(25m);
        _wallets.NextUpdateError = WalletErrors.NotFound(_studentId);
        var handler = CreateHandler(DailyMenuBuilder.On(Monday, _soup.Id));

        var result = await handler.HandleAsync(Command(payment: "Wallet"), CancellationToken.None);

        result.Error.Code.Should().Be("Wallet.NotFound");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_ADishWhosePriceChangesLater_When_PlacingOrder_Then_TheLineKeepsThePriceOfNow()
    {
        var handler = CreateHandler(DailyMenuBuilder.On(Monday, _soup.Id));

        var result = await handler.HandleAsync(Command(), CancellationToken.None);
        _soup.Update("Soup", "Soup", Price.Create(14m).Value, null, Allergens.None);

        _orders.Orders.Single().Lines.Single().UnitPrice.Should().Be(10m);
        result.Value.Total.Should().Be(10m);
    }

    private async Task<Wallet> WalletHoldingAsync(decimal balance)
    {
        var wallet = WalletBuilder.Holding(_studentId, balance, _clock);
        await _wallets.AddAsync(wallet);
        return wallet;
    }

    private PlaceOrderHandler CreateHandler(params DailyMenu[] menus) =>
        new(
            _orders,
            new FakeDailyMenuRepository(menus),
            new FakeMenuItemRepository(_soup),
            new FakeCartRepository(),
            new FakeAccountRepository(AccountBuilder.With("ana@info.uaic.ro")),
            new FakeEmailSender(),
            _wallets,
            _unitOfWork,
            new FakeSoldOutLog(),
            _clock.ToCanteenClock(),
            TestCanteenOptions.WithShare(50));

    private PlaceOrderCommand Command(int quantity = 1, string? payment = null) =>
        new(_studentId, Monday, DailyMenuBuilder.Noon, [new(_soup.Id, quantity)]) { Payment = payment };

    [Fact]
    [Trait("Rule", "R33")]
    public async Task Given_LessThanTheSumOfTwoLines_When_PlacingAWalletOrder_Then_ReturnsInsufficientFunds()
    {
        var pasta = MenuItemBuilder.Active("Pasta");
        var menu = DailyMenuBuilder.On(Monday, _soup.Id, pasta.Id);
        await WalletHoldingAsync(15m);
        var handler = new PlaceOrderHandler(
            _orders,
            new FakeDailyMenuRepository(menu),
            new FakeMenuItemRepository(_soup, pasta),
            new FakeCartRepository(),
            new FakeAccountRepository(AccountBuilder.With("ana@info.uaic.ro")),
            new FakeEmailSender(),
            _wallets,
            _unitOfWork,
            new FakeSoldOutLog(),
            _clock.ToCanteenClock(),
            TestCanteenOptions.WithShare(50));
        var command = new PlaceOrderCommand(_studentId, Monday, DailyMenuBuilder.Noon, [new(_soup.Id, 1), new(pasta.Id, 1)]) { Payment = "Wallet" };

        var result = await handler.HandleAsync(command, CancellationToken.None);

        result.Error.Code.Should().Be("Wallet.InsufficientFunds");
        _orders.Orders.Should().BeEmpty();
    }
}
