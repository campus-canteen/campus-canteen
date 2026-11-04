using CampusCanteen.Api.Features.Orders.MarkPickedUp;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Tests.Features.Orders.MarkPickedUp;

public sealed class MarkPickedUpHandlerTests
{
    private readonly TestClock _clock = TestClock.MondayMorning();
    private readonly Guid _soupId = MenuItemBuilder.Active("Soup").Id;
    private readonly FakeUnitOfWork _unitOfWork = new();

    [Fact]
    [Trait("Rule", "R7")]
    public async Task Given_PlacedOrderOnMenuDate_When_MarkingPickedUp_Then_UpdatesOrderAndSavesOnce()
    {
        var order = OrderBuilder.Placed(DailyMenuBuilder.On(new DateOnly(2026, 11, 2), _soupId), _soupId, _clock);
        var handler = CreateHandler(new FakeOrderRepository(order));

        var result = await handler.HandleAsync(new MarkPickedUpCommand(order.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        order.Status.Should().Be(OrderStatus.PickedUp);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_UnknownOrder_When_MarkingPickedUp_Then_ReturnsNotFoundAndDoesNotSave()
    {
        var handler = CreateHandler(new FakeOrderRepository());

        var result = await handler.HandleAsync(new MarkPickedUpCommand(Guid.CreateVersion7()), CancellationToken.None);

        result.Error.Code.Should().Be("Order.NotFound");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R7")]
    public async Task Given_PlacedOrderOnAnotherDate_When_MarkingPickedUp_Then_ReturnsNotOnMenuDateAndDoesNotSave()
    {
        var order = OrderBuilder.Placed(DailyMenuBuilder.On(new DateOnly(2026, 11, 3), _soupId), _soupId, _clock);
        var handler = CreateHandler(new FakeOrderRepository(order));

        var result = await handler.HandleAsync(new MarkPickedUpCommand(order.Id), CancellationToken.None);

        result.Error.Code.Should().Be("Order.NotOnMenuDate");
        order.Status.Should().Be(OrderStatus.Placed);
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R7")]
    public async Task Given_CancelledOrder_When_MarkingPickedUp_Then_ReturnsInvalidTransitionAndDoesNotSave()
    {
        var order = OrderBuilder.Placed(DailyMenuBuilder.On(new DateOnly(2026, 11, 2), _soupId), _soupId, _clock);
        order.Cancel(_clock.GetUtcNow().UtcDateTime, _clock.ToCanteenClock().CutoffUtc(order.MenuDate));
        var handler = CreateHandler(new FakeOrderRepository(order));

        var result = await handler.HandleAsync(new MarkPickedUpCommand(order.Id), CancellationToken.None);

        result.Error.Code.Should().Be("Order.InvalidTransition");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_RepositoryRefusesTheUpdate_When_MarkingPickedUp_Then_ReturnsItsErrorAndDoesNotSave()
    {
        var order = OrderBuilder.Placed(DailyMenuBuilder.On(new DateOnly(2026, 11, 2), _soupId), _soupId, _clock);
        var orders = new FakeOrderRepository(order) { NextUpdateError = OrderErrors.NotFound(order.Id) };
        var handler = CreateHandler(orders);

        var result = await handler.HandleAsync(new MarkPickedUpCommand(order.Id), CancellationToken.None);

        result.Error.Code.Should().Be("Order.NotFound");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    private MarkPickedUpHandler CreateHandler(FakeOrderRepository orders) =>
        new(orders, _unitOfWork, _clock.ToCanteenClock());
}
