using CampusCanteen.Api.Common;
using CampusCanteen.Api.Features.Orders.PlaceOrder;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Tests.Features.Orders.PlaceOrder;

public sealed class PlaceOrderHandlerTests
{
    [Fact]
    [Trait("Rule", "R1")]
    public async Task Given_CutoffPassed_When_PlacingOrder_Then_ReturnsOrdersClosedAndDoesNotSave()
    {
        var clock = TestClock.AtLocal(2026, 11, 2, 10, 0);
        var dish = MenuItemBuilder.Active("Soup");
        var handler = CreateHandler(clock, dish, DailyMenuBuilder.On(new DateOnly(2026, 11, 2), dish.Id));

        var result = await handler.HandleAsync(Command(dish.Id), CancellationToken.None);

        result.Error.Code.Should().Be("Order.OrdersClosed");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R4")]
    public async Task Given_UnknownDish_When_PlacingOrder_Then_ReturnsUnknownMenuItemAndDoesNotSave()
    {
        var clock = TestClock.MondayMorning();
        var dish = MenuItemBuilder.Active("Soup");
        var menu = DailyMenuBuilder.On(new DateOnly(2026, 11, 2), dish.Id);
        var handler = CreateHandler(clock, dish, menu);

        var result = await handler.HandleAsync(Command(Guid.CreateVersion7()), CancellationToken.None);

        result.Error.Code.Should().Be("DailyMenu.UnknownMenuItem");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R11")]
    public async Task Given_ActiveOrder_When_PlacingOrder_Then_ReturnsAlreadyExistsAndDoesNotSave()
    {
        var clock = TestClock.MondayMorning();
        var dish = MenuItemBuilder.Active("Soup");
        var menu = DailyMenuBuilder.On(new DateOnly(2026, 11, 2), dish.Id);
        var handler = CreateHandler(clock, dish, menu);
        _orders.HasActiveOrder = true;

        var result = await handler.HandleAsync(Command(dish.Id), CancellationToken.None);

        result.Error.Code.Should().Be("Order.AlreadyExists");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    private FakeOrderRepository _orders = null!;
    private FakeUnitOfWork _unitOfWork = null!;

    private PlaceOrderHandler CreateHandler(TestClock clock, MenuItem dish, DailyMenu menu)
    {
        _orders = new FakeOrderRepository();
        _unitOfWork = new FakeUnitOfWork();
        return new(
            _orders,
            new FakeDailyMenuRepository(menu),
            new FakeMenuItemRepository(dish),
            _unitOfWork,
            clock.ToCanteenClock(),
            clock);
    }

    private static PlaceOrderCommand Command(Guid dishId) =>
        new(Guid.CreateVersion7(), new DateOnly(2026, 11, 2), new TimeOnly(12, 0), [new(dishId, 1)]);
}
