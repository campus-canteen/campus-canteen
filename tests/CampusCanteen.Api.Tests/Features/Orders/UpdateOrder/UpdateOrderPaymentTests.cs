using CampusCanteen.Api.Features.Orders.UpdateOrder;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.MenuItems;
using CampusCanteen.Domain.Orders;
using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.Tests.Features.Orders.UpdateOrder;

[Trait("Decision", "D66")]
public sealed class UpdateOrderPaymentTests
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    private readonly TestClock _clock = TestClock.MondayMorning();
    private readonly MenuItem _soup = MenuItemBuilder.Active("Soup");
    private readonly MenuItem _pasta = MenuItemBuilder.Active("Pasta");
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeWalletRepository _wallets = new();
    private readonly Guid _studentId = Guid.CreateVersion7();

    [Fact]
    public async Task Given_AWalletOrderThatGrows_When_UpdatingOrder_Then_ChargesTheDifferenceInTheSameSave()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id, _pasta.Id);
        var wallet = await WalletHoldingAsync(50m);
        var order = OrderBuilder.PaidFromWallet(menu, _clock, wallet, Line(_soup.Id, 1, 8m));
        var handler = CreateHandler(order, menu);

        var result = await handler.HandleAsync(Command(order, (_soup.Id, 2), (_pasta.Id, 1)), CancellationToken.None);

        result.Value.Total.Should().Be(26m);
        result.Value.Payment.Should().Be("Wallet");
        result.Value.Lines.Should().BeEquivalentTo([new UpdateOrderLineResponse(_soup.Id, 2, 8m), new UpdateOrderLineResponse(_pasta.Id, 1, 10m)]);
        wallet.Balance.Should().Be(24m);
        wallet.ChargedFor(order.Id).Should().Be(26m);
        _wallets.UpdateCount.Should().Be(1);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_AWalletOrderThatShrinks_When_UpdatingOrder_Then_RefundsTheDifference()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var wallet = await WalletHoldingAsync(50m);
        var order = OrderBuilder.PaidFromWallet(menu, _clock, wallet, Line(_soup.Id, 3, 10m));
        var handler = CreateHandler(order, menu);

        var result = await handler.HandleAsync(Command(order, (_soup.Id, 1)), CancellationToken.None);

        result.Value.Total.Should().Be(10m);
        wallet.Balance.Should().Be(40m);
        wallet.Entries[^1].Kind.Should().Be(WalletEntryKind.Refund);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_TooLittleForTheExtra_When_UpdatingOrder_Then_ReturnsInsufficientFundsAndMovesNothing()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var wallet = await WalletHoldingAsync(15m);
        var order = OrderBuilder.PaidFromWallet(menu, _clock, wallet, Line(_soup.Id, 1, 10m));
        var handler = CreateHandler(order, menu);

        var result = await handler.HandleAsync(Command(order, (_soup.Id, 2)), CancellationToken.None);

        result.Error.Code.Should().Be("Wallet.InsufficientFunds");
        order.Lines.Single().Quantity.Should().Be(1);
        menu.Entries.Single().PortionsLeft.Should().Be(9);
        wallet.Balance.Should().Be(5m);
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_OnlyTheWindowMoves_When_UpdatingAWalletOrder_Then_NoMoneyMoves()
    {
        var quarter = DailyMenuBuilder.Noon.AddMinutes(15);
        var menu = DailyMenu.Publish(
            Monday, [new NewMenuEntry(_soup.Id, 10)], [DailyMenuBuilder.Slot(), new NewPickupSlot(quarter, quarter.AddMinutes(15), 5)], Monday).Value;
        var wallet = await WalletHoldingAsync(50m);
        var order = OrderBuilder.PaidFromWallet(menu, _clock, wallet, Line(_soup.Id, 1, 10m));
        var handler = CreateHandler(order, menu);

        var result = await handler.HandleAsync(
            new UpdateOrderCommand(order.Id, order.StudentId, quarter, [new NewOrderLine(_soup.Id, 1)]),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        wallet.Balance.Should().Be(40m);
        _wallets.UpdateCount.Should().Be(0);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_AWalletOrderWhoseWalletIsGone_When_UpdatingOrder_Then_ReturnsWalletNotFound()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var order = OrderBuilder.PaidFromWallet(menu, _clock, WalletBuilder.Holding(_studentId, 50m, _clock), Line(_soup.Id, 1, 10m));
        var handler = CreateHandler(order, menu);

        var result = await handler.HandleAsync(Command(order, (_soup.Id, 2)), CancellationToken.None);

        result.Error.Code.Should().Be("Wallet.NotFound");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_TheWalletCannotBeMarked_When_UpdatingOrder_Then_ReturnsTheErrorAndDoesNotSave()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var wallet = await WalletHoldingAsync(50m);
        var order = OrderBuilder.PaidFromWallet(menu, _clock, wallet, Line(_soup.Id, 1, 10m));
        _wallets.NextUpdateError = WalletErrors.NotFound(_studentId);
        var handler = CreateHandler(order, menu);

        var result = await handler.HandleAsync(Command(order, (_soup.Id, 2)), CancellationToken.None);

        result.Error.Code.Should().Be("Wallet.NotFound");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_TheOrderCannotBeMarked_When_UpdatingAWalletOrder_Then_ReturnsTheErrorAndChargesNothing()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var wallet = await WalletHoldingAsync(50m);
        var order = OrderBuilder.PaidFromWallet(menu, _clock, wallet, Line(_soup.Id, 1, 10m));
        var orders = new FakeOrderRepository(order) { NextUpdateError = OrderErrors.NotFound(order.Id) };
        var handler = CreateHandler(orders, menu);

        var result = await handler.HandleAsync(Command(order, (_soup.Id, 2)), CancellationToken.None);

        result.Error.Code.Should().Be("Order.NotFound");
        wallet.Balance.Should().Be(40m);
        _unitOfWork.SaveCount.Should().Be(0);
    }

    private async Task<Wallet> WalletHoldingAsync(decimal balance)
    {
        var wallet = WalletBuilder.Holding(_studentId, balance, _clock);
        await _wallets.AddAsync(wallet);
        return wallet;
    }

    private UpdateOrderHandler CreateHandler(Order order, DailyMenu menu) => CreateHandler(new FakeOrderRepository(order), menu);

    private UpdateOrderHandler CreateHandler(FakeOrderRepository orders, DailyMenu menu) =>
        new(
            orders,
            new FakeDailyMenuRepository(menu),
            new FakeMenuItemRepository(_soup, _pasta),
            _wallets,
            TestWaitlist.Notifier(),
            _unitOfWork,
            new FakeSoldOutLog(),
            _clock.ToCanteenClock(),
            TestCanteenOptions.WithShare(50));

    private static NewOrderLine Line(Guid dish, int quantity, decimal price) => new(dish, quantity) { UnitPrice = price };

    private static UpdateOrderCommand Command(Order order, params (Guid Dish, int Quantity)[] lines) =>
        new(order.Id, order.StudentId, order.Pickup.Start, [.. lines.Select(line => new NewOrderLine(line.Dish, line.Quantity))]);
}
