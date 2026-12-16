using CampusCanteen.Api.Features.Orders.UpdateOrder;
using CampusCanteen.Domain.MenuItems;
using CampusCanteen.Domain.Notifications;
using CampusCanteen.Domain.Orders;
using CampusCanteen.Domain.Waitlists;

namespace CampusCanteen.Api.Tests.Features.Orders.UpdateOrder;

[Trait("Rule", "R41")]
public sealed class UpdateOrderWaitlistTests
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    private readonly TestClock _clock = TestClock.MondayMorning();
    private readonly MenuItem _soup = MenuItemBuilder.Active("Ciorbă");
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeNotificationRepository _notifications = new();

    [Fact]
    public async Task Given_ASoldOutDishShrunk_When_SomeoneWaits_Then_TellsThemInTheSameSave()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var order = OrderBuilder.Placed(menu, _clock, new NewOrderLine(_soup.Id, 2));
        menu.ReservePortions(_soup.Id, 8);
        var waiting = WaitlistEntry.Join(Guid.CreateVersion7(), Monday, _soup.Id, _clock.GetUtcNow().UtcDateTime).Value;
        var waitlists = new FakeWaitlistRepository(waiting);
        var handler = new UpdateOrderHandler(
            new FakeOrderRepository(order),
            new FakeDailyMenuRepository(menu),
            new FakeMenuItemRepository(_soup),
            new FakeWalletRepository(),
            TestWaitlist.Notifier(waitlists, _notifications, _soup),
            _unitOfWork,
            new FakeSoldOutLog(),
            _clock.ToCanteenClock(),
            TestCanteenOptions.Default);
        var command = new UpdateOrderCommand(order.Id, order.StudentId, order.Pickup.Start, [new NewOrderLine(_soup.Id, 1)]);

        var result = await handler.HandleAsync(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _notifications.Notifications.Should().ContainSingle().Which.Kind.Should().Be(NotificationKind.DishBack);
        waitlists.Entries.Should().BeEmpty();
        _unitOfWork.SaveCount.Should().Be(1);
    }
}
