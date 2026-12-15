using CampusCanteen.Api.Features.Orders.UndoOrderMark;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Tests.Features.Orders.UndoOrderMark;

public sealed class UndoOrderMarkHandlerTests
{
    private readonly TestClock _clock = TestClock.MondayMorning();
    private readonly Guid _soupId = MenuItemBuilder.Active("Soup").Id;
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeNotificationRepository _notifications = new();

    [Fact]
    [Trait("Rule", "R27")]
    public async Task Given_PickedUpOrderOnMenuDate_When_UndoingMark_Then_UpdatesOrderAndSavesOnce()
    {
        var order = OrderBuilder.Placed(DailyMenuBuilder.On(new DateOnly(2026, 11, 2), _soupId), _soupId, _clock);
        order.MarkPickedUp(_clock.ToCanteenClock().Today);
        var handler = CreateHandler(new FakeOrderRepository(order));

        var result = await handler.HandleAsync(new UndoOrderMarkCommand(order.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        order.Status.Should().Be(OrderStatus.Placed);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_UnknownOrder_When_UndoingMark_Then_ReturnsNotFoundAndDoesNotSave()
    {
        var handler = CreateHandler(new FakeOrderRepository());

        var result = await handler.HandleAsync(new UndoOrderMarkCommand(Guid.CreateVersion7()), CancellationToken.None);

        result.Error.Code.Should().Be("Order.NotFound");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R27")]
    public async Task Given_PlacedOrder_When_UndoingMark_Then_ReturnsInvalidTransitionAndDoesNotSave()
    {
        var order = OrderBuilder.Placed(DailyMenuBuilder.On(new DateOnly(2026, 11, 2), _soupId), _soupId, _clock);
        var handler = CreateHandler(new FakeOrderRepository(order));

        var result = await handler.HandleAsync(new UndoOrderMarkCommand(order.Id), CancellationToken.None);

        result.Error.Code.Should().Be("Order.InvalidTransition");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_RepositoryRefusesTheUpdate_When_UndoingMark_Then_ReturnsItsErrorAndDoesNotSave()
    {
        var order = OrderBuilder.Placed(DailyMenuBuilder.On(new DateOnly(2026, 11, 2), _soupId), _soupId, _clock);
        order.MarkPickedUp(_clock.ToCanteenClock().Today);
        var orders = new FakeOrderRepository(order) { NextUpdateError = OrderErrors.NotFound(order.Id) };
        var handler = CreateHandler(orders);

        var result = await handler.HandleAsync(new UndoOrderMarkCommand(order.Id), CancellationToken.None);

        result.Error.Code.Should().Be("Order.NotFound");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_SaveFails_When_UndoingMark_Then_ReturnsSaveError()
    {
        var order = OrderBuilder.Placed(DailyMenuBuilder.On(new DateOnly(2026, 11, 2), _soupId), _soupId, _clock);
        order.MarkPickedUp(_clock.ToCanteenClock().Today);
        _unitOfWork.NextSaveError = ConcurrencyErrors.Conflict;
        var handler = CreateHandler(new FakeOrderRepository(order));

        var result = await handler.HandleAsync(new UndoOrderMarkCommand(order.Id), CancellationToken.None);

        result.Error.Code.Should().Be("Concurrency.Conflict");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    private UndoOrderMarkHandler CreateHandler(FakeOrderRepository orders) =>
        new(orders, _notifications, _unitOfWork, _clock.ToCanteenClock());
}
