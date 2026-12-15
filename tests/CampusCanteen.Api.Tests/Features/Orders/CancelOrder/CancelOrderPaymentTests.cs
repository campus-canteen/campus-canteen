using CampusCanteen.Api.Features.Orders.CancelOrder;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.MenuItems;
using CampusCanteen.Domain.Orders;
using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.Tests.Features.Orders.CancelOrder;

[Trait("Decision", "D66")]
public sealed class CancelOrderPaymentTests
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    private readonly TestClock _clock = TestClock.MondayMorning();
    private readonly MenuItem _soup = MenuItemBuilder.Active("Soup");
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeWalletRepository _wallets = new();
    private readonly Guid _studentId = Guid.CreateVersion7();

    [Fact]
    public async Task Given_AWalletOrder_When_Cancelling_Then_RefundsTheWholeChargeInTheSameSave()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var wallet = await WalletHoldingAsync(30m);
        var order = OrderBuilder.PaidFromWallet(menu, _clock, wallet, new NewOrderLine(_soup.Id, 2) { UnitPrice = 10m });
        var handler = CreateHandler(new FakeOrderRepository(order), menu);

        var result = await handler.HandleAsync(new CancelOrderCommand(order.Id, order.StudentId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        order.Status.Should().Be(OrderStatus.Cancelled);
        wallet.Balance.Should().Be(30m);
        wallet.Entries[^1].Kind.Should().Be(WalletEntryKind.Refund);
        wallet.Entries[^1].Amount.Should().Be(20m);
        _wallets.UpdateCount.Should().Be(1);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_AnOrderPaidAtTheCounter_When_Cancelling_Then_NoWalletIsRead()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var order = OrderBuilder.Placed(menu, _soup.Id, _clock);
        var handler = CreateHandler(new FakeOrderRepository(order), menu);

        var result = await handler.HandleAsync(new CancelOrderCommand(order.Id, order.StudentId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _wallets.UpdateCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_AWalletOrderWhoseWalletIsGone_When_Cancelling_Then_ReturnsWalletNotFoundAndChangesNothing()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var order = OrderBuilder.PaidFromWallet(menu, _clock, WalletBuilder.Holding(_studentId, 30m, _clock), new NewOrderLine(_soup.Id, 1) { UnitPrice = 10m });
        var handler = CreateHandler(new FakeOrderRepository(order), menu);

        var result = await handler.HandleAsync(new CancelOrderCommand(order.Id, order.StudentId), CancellationToken.None);

        result.Error.Code.Should().Be("Wallet.NotFound");
        order.Status.Should().Be(OrderStatus.Placed);
        menu.Entries.Single().PortionsLeft.Should().Be(9);
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_TheWalletCannotBeMarked_When_Cancelling_Then_ReturnsTheErrorAndDoesNotSave()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var wallet = await WalletHoldingAsync(30m);
        var order = OrderBuilder.PaidFromWallet(menu, _clock, wallet, new NewOrderLine(_soup.Id, 1) { UnitPrice = 10m });
        _wallets.NextUpdateError = WalletErrors.NotFound(_studentId);
        var handler = CreateHandler(new FakeOrderRepository(order), menu);

        var result = await handler.HandleAsync(new CancelOrderCommand(order.Id, order.StudentId), CancellationToken.None);

        result.Error.Code.Should().Be("Wallet.NotFound");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    private async Task<Wallet> WalletHoldingAsync(decimal balance)
    {
        var wallet = WalletBuilder.Holding(_studentId, balance, _clock);
        await _wallets.AddAsync(wallet);
        return wallet;
    }

    private CancelOrderHandler CreateHandler(FakeOrderRepository orders, DailyMenu menu) =>
        new(orders, new FakeDailyMenuRepository(menu), _wallets, TestWaitlist.Notifier(), _unitOfWork, _clock.ToCanteenClock());
}
