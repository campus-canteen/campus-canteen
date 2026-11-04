using CampusCanteen.Api.Features.Orders.MarkPickedUp;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Tests.Features.Orders.MarkPickedUp;

public sealed class MarkPickedUpHandlerTests
{
    [Fact]
    [Trait("Rule", "R7")]
    public async Task Given_PlacedOrderOnMenuDate_When_MarkingPickedUp_Then_ReturnsSuccess()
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
        var unitOfWork = new FakeUnitOfWork();
        var handler = new MarkPickedUpHandler(
            new FakeOrderRepository(order),
            unitOfWork,
            clock.ToCanteenClock());

        var result = await handler.HandleAsync(new MarkPickedUpCommand(order.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        order.Status.Should().Be(OrderStatus.PickedUp);
        unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R7")]
    public async Task Given_PlacedOrderOnAnotherDate_When_MarkingPickedUp_Then_ReturnsNotOnMenuDateAndDoesNotSave()
    {
        var clock = TestClock.MondayMorning();
        var dish = MenuItemBuilder.Active("Soup");
        var menu = DailyMenuBuilder.On(new DateOnly(2026, 11, 3), dish.Id);
        var order = Order.Place(
            Guid.CreateVersion7(),
            menu.Date,
            PickupWindow.Create(DailyMenuBuilder.Noon, DailyMenuBuilder.Noon.AddMinutes(15)).Value,
            clock.GetUtcNow().UtcDateTime,
            [new NewOrderLine(dish.Id, 1)]).Value;
        var unitOfWork = new FakeUnitOfWork();
        var handler = new MarkPickedUpHandler(
            new FakeOrderRepository(order),
            unitOfWork,
            clock.ToCanteenClock());

        var result = await handler.HandleAsync(new MarkPickedUpCommand(order.Id), CancellationToken.None);

        result.Error.Code.Should().Be("Order.NotOnMenuDate");
        order.Status.Should().Be(OrderStatus.Placed);
        unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R7")]
    public async Task Given_CancelledOrder_When_MarkingPickedUp_Then_ReturnsInvalidTransitionAndDoesNotSave()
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
        order.Cancel(clock.GetUtcNow().UtcDateTime, clock.ToCanteenClock().CutoffUtc(menu.Date));
        var unitOfWork = new FakeUnitOfWork();
        var handler = new MarkPickedUpHandler(
            new FakeOrderRepository(order),
            unitOfWork,
            clock.ToCanteenClock());

        var result = await handler.HandleAsync(new MarkPickedUpCommand(order.Id), CancellationToken.None);

        result.Error.Code.Should().Be("Order.InvalidTransition");
        unitOfWork.SaveCount.Should().Be(0);
    }
}
