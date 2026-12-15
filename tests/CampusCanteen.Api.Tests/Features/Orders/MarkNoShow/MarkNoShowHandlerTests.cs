using CampusCanteen.Api.Features.Orders.MarkNoShow;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Tests.Features.Orders.MarkNoShow;

public sealed class MarkNoShowHandlerTests
{
    /// <summary>From Monday 09:30 to 12:16, one minute after the 12:00–12:15 window ended.</summary>
    private static readonly TimeSpan PastTheWindow = new(2, 46, 0);

    private readonly TestClock _clock = TestClock.MondayMorning();
    private readonly Guid _soupId = MenuItemBuilder.Active("Soup").Id;
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeNotificationRepository _notifications = new();
    private readonly DailyMenu _menu;
    private readonly Order _order;

    public MarkNoShowHandlerTests()
    {
        _menu = DailyMenuBuilder.On(new DateOnly(2026, 11, 2), _soupId);
        _order = OrderBuilder.Placed(_menu, _soupId, _clock);
    }

    [Fact]
    [Trait("Rule", "R6")]
    public async Task Given_PlacedOrderAfterPickupWindow_When_MarkingNoShow_Then_UpdatesOrderAndKeepsTheReservation()
    {
        _clock.Advance(PastTheWindow);
        var handler = CreateHandler(new FakeOrderRepository(_order));

        var result = await handler.HandleAsync(new MarkNoShowCommand(_order.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _order.Status.Should().Be(OrderStatus.NoShow);
        _menu.Entries.Single().PortionsLeft.Should().Be(9);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R6")]
    public async Task Given_PlacedOrderBeforePickupWindowEnds_When_MarkingNoShow_Then_ReturnsTooEarlyAndDoesNotSave()
    {
        var handler = CreateHandler(new FakeOrderRepository(_order));

        var result = await handler.HandleAsync(new MarkNoShowCommand(_order.Id), CancellationToken.None);

        result.Error.Code.Should().Be("Order.TooEarlyForNoShow");
        _order.Status.Should().Be(OrderStatus.Placed);
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_UnknownOrder_When_MarkingNoShow_Then_ReturnsNotFoundAndDoesNotSave()
    {
        var handler = CreateHandler(new FakeOrderRepository());

        var result = await handler.HandleAsync(new MarkNoShowCommand(Guid.CreateVersion7()), CancellationToken.None);

        result.Error.Code.Should().Be("Order.NotFound");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_RepositoryRefusesTheUpdate_When_MarkingNoShow_Then_ReturnsItsErrorAndDoesNotSave()
    {
        _clock.Advance(PastTheWindow);
        var orders = new FakeOrderRepository(_order) { NextUpdateError = OrderErrors.NotFound(_order.Id) };
        var handler = CreateHandler(orders);

        var result = await handler.HandleAsync(new MarkNoShowCommand(_order.Id), CancellationToken.None);

        result.Error.Code.Should().Be("Order.NotFound");
        _unitOfWork.SaveCount.Should().Be(0);
    }

    private MarkNoShowHandler CreateHandler(FakeOrderRepository orders) =>
        new(orders, _notifications, _unitOfWork, _clock.ToCanteenClock());
}
