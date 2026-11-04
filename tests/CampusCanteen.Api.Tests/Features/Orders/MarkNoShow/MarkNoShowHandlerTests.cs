using CampusCanteen.Api.Features.Orders.MarkNoShow;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Tests.Features.Orders.MarkNoShow;

public sealed class MarkNoShowHandlerTests
{
    [Fact]
    [Trait("Rule", "R6")]
    public async Task Given_PlacedOrderAfterPickupWindow_When_MarkingNoShow_Then_UpdatesOrder()
    {
        var clock = TestClock.MondayMorning();
        var dish = MenuItemBuilder.Active("Soup");
        var menu = DailyMenuBuilder.On(new DateOnly(2026, 11, 2), dish.Id);
        var order = CreateOrder(clock, menu, dish.Id);
        clock.Advance(TimeSpan.FromHours(2).Add(TimeSpan.FromMinutes(46)));
        var unitOfWork = new FakeUnitOfWork();
        var handler = new MarkNoShowHandler(new FakeOrderRepository(order), unitOfWork, clock.ToCanteenClock());

        var result = await handler.HandleAsync(new MarkNoShowCommand(order.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        order.Status.Should().Be(OrderStatus.NoShow);
        unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R6")]
    public async Task Given_PlacedOrderBeforePickupWindowEnds_When_MarkingNoShow_Then_ReturnsTooEarlyAndDoesNotSave()
    {
        var clock = TestClock.MondayMorning();
        var dish = MenuItemBuilder.Active("Soup");
        var menu = DailyMenuBuilder.On(new DateOnly(2026, 11, 2), dish.Id);
        var order = CreateOrder(clock, menu, dish.Id);
        var unitOfWork = new FakeUnitOfWork();
        var handler = new MarkNoShowHandler(new FakeOrderRepository(order), unitOfWork, clock.ToCanteenClock());

        var result = await handler.HandleAsync(new MarkNoShowCommand(order.Id), CancellationToken.None);

        result.Error.Code.Should().Be("Order.TooEarlyForNoShow");
        order.Status.Should().Be(OrderStatus.Placed);
        unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R6")]
    public async Task Given_UnknownOrder_When_MarkingNoShow_Then_ReturnsNotFoundAndDoesNotSave()
    {
        var clock = TestClock.MondayMorning();
        var unitOfWork = new FakeUnitOfWork();
        var handler = new MarkNoShowHandler(new FakeOrderRepository(), unitOfWork, clock.ToCanteenClock());

        var result = await handler.HandleAsync(new MarkNoShowCommand(Guid.CreateVersion7()), CancellationToken.None);

        result.Error.Code.Should().Be("Order.NotFound");
        unitOfWork.SaveCount.Should().Be(0);
    }

    private static Order CreateOrder(TestClock clock, DailyMenu menu, Guid dishId) =>
        Order.Place(
            Guid.CreateVersion7(),
            menu.Date,
            PickupWindow.Create(DailyMenuBuilder.Noon, DailyMenuBuilder.Noon.AddMinutes(15)).Value,
            clock.GetUtcNow().UtcDateTime,
            [new NewOrderLine(dishId, 1)]).Value;
}
