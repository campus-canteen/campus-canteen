using CampusCanteen.Api.Features.Orders.CancelOrder;
using CampusCanteen.Domain.MenuItems;
using CampusCanteen.Domain.Notifications;
using CampusCanteen.Domain.Orders;
using CampusCanteen.Domain.Waitlists;

namespace CampusCanteen.Api.Tests.Features.Orders.CancelOrder;

[Trait("Rule", "R41")]
public sealed class CancelOrderWaitlistTests
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    private readonly TestClock _clock = TestClock.MondayMorning();
    private readonly MenuItem _soup = MenuItemBuilder.Active("Ciorbă");
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeNotificationRepository _notifications = new();

    [Fact]
    public async Task Given_TheLastPortionsCancelled_When_SomeoneWaits_Then_TellsThemInTheSameSave()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        var order = OrderBuilder.Placed(menu, _clock, new NewOrderLine(_soup.Id, 2));
        menu.ReservePortions(_soup.Id, 8);
        var waiting = WaitlistEntry.Join(Guid.CreateVersion7(), Monday, _soup.Id, _clock.GetUtcNow().UtcDateTime).Value;
        var waitlists = new FakeWaitlistRepository(waiting);
        var handler = new CancelOrderHandler(
            new FakeOrderRepository(order),
            new FakeDailyMenuRepository(menu),
            new FakeWalletRepository(),
            TestWaitlist.Notifier(waitlists, _notifications, _soup),
            _unitOfWork,
            _clock.ToCanteenClock());

        var result = await handler.HandleAsync(new CancelOrderCommand(order.Id, order.StudentId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _notifications.Notifications.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            AccountId = waiting.StudentId,
            Kind = NotificationKind.DishBack,
            MenuItemId = (Guid?)_soup.Id,
        });
        waitlists.Entries.Should().BeEmpty();
        _unitOfWork.SaveCount.Should().Be(1);
    }
}
