using CampusCanteen.Api.Features.Orders.CancelOrder;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Tests.Features.Orders.CancelOrder;

public sealed class CancelOrderHandlerTests
{
    [Fact]
    [Trait("Rule", "R2")]
    public async Task Given_PlacedOrderBeforeCutoff_When_Cancelling_Then_ReleasesStockAndSlot()
    {
        var clock = TestClock.MondayMorning();
        var dish = MenuItemBuilder.Active("Soup");
        var menu = DailyMenuBuilder.On(new DateOnly(2026, 11, 2), dish.Id);
        menu.ReservePortions(dish.Id, 1);
        menu.BookSlot(DailyMenuBuilder.Noon);
        var order = Order.Place(
            Guid.CreateVersion7(),
            menu.Date,
            PickupWindow.Create(DailyMenuBuilder.Noon, DailyMenuBuilder.Noon.AddMinutes(15)).Value,
            clock.GetUtcNow().UtcDateTime,
            [new NewOrderLine(dish.Id, 1)]).Value;
        var orders = new FakeOrderRepository(order);
        var dailyMenus = new FakeDailyMenuRepository(menu);
        var unitOfWork = new FakeUnitOfWork();
        var handler = new CancelOrderHandler(orders, dailyMenus, unitOfWork, clock.ToCanteenClock(), clock);

        var result = await handler.HandleAsync(new CancelOrderCommand(order.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        order.Status.Should().Be(OrderStatus.Cancelled);
        menu.Entries.Single().PortionsLeft.Should().Be(10);
        menu.Slots.Single().Booked.Should().Be(0);
        unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R2")]
    public async Task Given_UnknownOrder_When_Cancelling_Then_ReturnsNotFoundAndDoesNotSave()
    {
        var clock = TestClock.MondayMorning();
        var unitOfWork = new FakeUnitOfWork();
        var handler = new CancelOrderHandler(
            new FakeOrderRepository(),
            new FakeDailyMenuRepository(),
            unitOfWork,
            clock.ToCanteenClock(),
            clock);

        var result = await handler.HandleAsync(new CancelOrderCommand(Guid.CreateVersion7()), CancellationToken.None);

        result.Error.Code.Should().Be("Order.NotFound");
        unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R2")]
    public async Task Given_PickedUpOrder_When_Cancelling_Then_ReturnsInvalidTransitionAndDoesNotSave()
    {
        var clock = TestClock.MondayMorning();
        var dish = MenuItemBuilder.Active("Soup");
        var menu = DailyMenuBuilder.On(new DateOnly(2026, 11, 2), dish.Id);
        var order = Order.Place(
            Guid.CreateVersion7(),
            menu.Date,
            PickupWindow.Create(DailyMenuBuilder.Noon, DailyMenuBuilder.Noon.AddMinutes(15)).Value,
            clock.GetUtcNow().UtcDateTime,
            [new NewOrderLine(dish.Id, 1)]).Value;
        order.MarkPickedUp(menu.Date);
        var unitOfWork = new FakeUnitOfWork();
        var handler = new CancelOrderHandler(
            new FakeOrderRepository(order),
            new FakeDailyMenuRepository(menu),
            unitOfWork,
            clock.ToCanteenClock(),
            clock);

        var result = await handler.HandleAsync(new CancelOrderCommand(order.Id), CancellationToken.None);

        result.Error.Code.Should().Be("Order.InvalidTransition");
        unitOfWork.SaveCount.Should().Be(0);
    }
}
