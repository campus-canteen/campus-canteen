using CampusCanteen.Api.Features.Orders.CancelOrder;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.MenuItems;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Tests.Features.Orders.CancelOrder;

public sealed class CancelOrderHandlerTests
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    private readonly TestClock _clock = TestClock.MondayMorning();
    private readonly MenuItem _soup = MenuItemBuilder.Active("Soup");
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeWalletRepository _wallets = new();

    [Fact]
    [Trait("Rule", "R8")]
    public async Task Given_PlacedOrderBeforeCutoff_When_Cancelling_Then_ReleasesStockAndSlotAndSavesOnce()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var order = OrderBuilder.Placed(menu, _soup.Id, _clock);
        var handler = CreateHandler(new FakeOrderRepository(order), menu);

        var result = await handler.HandleAsync(new CancelOrderCommand(order.Id, order.StudentId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        order.Status.Should().Be(OrderStatus.Cancelled);
        menu.Entries.Single().PortionsLeft.Should().Be(10);
        menu.Slots.Single().Booked.Should().Be(0);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_UnknownOrder_When_Cancelling_Then_ReturnsNotFoundAndDoesNotSave()
    {
        var handler = CreateHandler(new FakeOrderRepository());

        var result = await handler.HandleAsync(new CancelOrderCommand(Guid.CreateVersion7(), Guid.CreateVersion7()), CancellationToken.None);

        result.Error.Code.Should().Be("Order.NotFound");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_AnotherStudentsOrder_When_Cancelling_Then_ReturnsNotFoundAndChangesNothing()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var order = OrderBuilder.Placed(menu, _soup.Id, _clock);
        var handler = CreateHandler(new FakeOrderRepository(order), menu);

        var result = await handler.HandleAsync(new CancelOrderCommand(order.Id, Guid.CreateVersion7()), CancellationToken.None);

        result.Error.Code.Should().Be("Order.NotFound");
        order.Status.Should().Be(OrderStatus.Placed);
        menu.Entries.Single().PortionsLeft.Should().Be(9);
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_OrderWhoseMenuIsGone_When_Cancelling_Then_ReturnsDailyMenuNotFoundAndDoesNotSave()
    {
        var order = OrderBuilder.Placed(DailyMenuBuilder.On(Monday, _soup.Id), _soup.Id, _clock);
        var handler = CreateHandler(new FakeOrderRepository(order));

        var result = await handler.HandleAsync(new CancelOrderCommand(order.Id, order.StudentId), CancellationToken.None);

        result.Error.Code.Should().Be("DailyMenu.NotFound");
        order.Status.Should().Be(OrderStatus.Placed);
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R2")]
    public async Task Given_CutoffReached_When_Cancelling_Then_ReturnsCancelWindowClosedAndKeepsTheReservation()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var order = OrderBuilder.Placed(menu, _soup.Id, _clock);
        _clock.Advance(TimeSpan.FromMinutes(30));
        var handler = CreateHandler(new FakeOrderRepository(order), menu);

        var result = await handler.HandleAsync(new CancelOrderCommand(order.Id, order.StudentId), CancellationToken.None);

        result.Error.Code.Should().Be("Order.CancelWindowClosed");
        menu.Entries.Single().PortionsLeft.Should().Be(9);
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R2")]
    public async Task Given_PickedUpOrder_When_Cancelling_Then_ReturnsInvalidTransitionAndDoesNotSave()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var order = OrderBuilder.Placed(menu, _soup.Id, _clock);
        order.MarkPickedUp(Monday);
        var handler = CreateHandler(new FakeOrderRepository(order), menu);

        var result = await handler.HandleAsync(new CancelOrderCommand(order.Id, order.StudentId), CancellationToken.None);

        result.Error.Code.Should().Be("Order.InvalidTransition");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R8")]
    public async Task Given_MenuWithoutTheReservedPortions_When_Cancelling_Then_ReturnsReleaseExceedsReservedAndDoesNotSave()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var order = OrderBuilder.PlacedWithoutReservation(menu, _soup.Id, _clock);
        var handler = CreateHandler(new FakeOrderRepository(order), menu);

        var result = await handler.HandleAsync(new CancelOrderCommand(order.Id, order.StudentId), CancellationToken.None);

        result.Error.Code.Should().Be("DailyMenu.ReleaseExceedsReserved");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R8")]
    public async Task Given_MenuWithoutTheBookedSlot_When_Cancelling_Then_ReturnsSlotNotBookedAndDoesNotSave()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var order = OrderBuilder.PlacedWithoutReservation(menu, _soup.Id, _clock);
        menu.ReservePortions(_soup.Id, 1);
        var handler = CreateHandler(new FakeOrderRepository(order), menu);

        var result = await handler.HandleAsync(new CancelOrderCommand(order.Id, order.StudentId), CancellationToken.None);

        result.Error.Code.Should().Be("PickupSlot.NotBooked");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_RepositoryRefusesTheUpdate_When_Cancelling_Then_ReturnsItsErrorAndDoesNotSave()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var order = OrderBuilder.Placed(menu, _soup.Id, _clock);
        var orders = new FakeOrderRepository(order) { NextUpdateError = OrderErrors.NotFound(order.Id) };
        var handler = CreateHandler(orders, menu);

        var result = await handler.HandleAsync(new CancelOrderCommand(order.Id, order.StudentId), CancellationToken.None);

        result.Error.Code.Should().Be("Order.NotFound");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R5")]
    public async Task Given_SaveLosesARace_When_Cancelling_Then_ReturnsConflict()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var order = OrderBuilder.Placed(menu, _soup.Id, _clock);
        _unitOfWork.NextSaveError = ConcurrencyErrors.Conflict;
        var handler = CreateHandler(new FakeOrderRepository(order), menu);

        var result = await handler.HandleAsync(new CancelOrderCommand(order.Id, order.StudentId), CancellationToken.None);

        result.Error.Code.Should().Be("Concurrency.Conflict");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    private CancelOrderHandler CreateHandler(FakeOrderRepository orders, params DailyMenu[] menus) =>
        new(orders, new FakeDailyMenuRepository(menus), _wallets, TestWaitlist.Notifier(), _unitOfWork, _clock.ToCanteenClock());
}
