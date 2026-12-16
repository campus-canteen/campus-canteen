using CampusCanteen.Api.Features.Orders.UndoOrderMark;
using CampusCanteen.Domain.Notifications;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Tests.Features.Orders.UndoOrderMark;

[Trait("Rule", "R39")]
public sealed class UndoOrderMarkNotificationTests
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    private readonly TestClock _clock = TestClock.MondayMorning();
    private readonly Guid _soup = MenuItemBuilder.Active("Soup").Id;
    private readonly FakeUnitOfWork _unitOfWork = new();

    [Fact]
    [Trait("Rule", "R27")]
    public async Task Given_AnUndoneNoShow_When_Undoing_Then_RemovesItsNotificationOnly()
    {
        var order = OrderBuilder.Placed(DailyMenuBuilder.On(Monday, _soup), _soup, _clock);
        _clock.Advance(new TimeSpan(2, 46, 0));
        var now = _clock.GetUtcNow().UtcDateTime;
        order.MarkNoShow(now, now);
        var other = Notification.TopUpCredited(order.StudentId, 10m, now);
        var notifications = new FakeNotificationRepository(Notification.NoShowRecorded(order.StudentId, order.Id, Monday, null, now), other);

        var result = await CreateHandler(order, notifications).HandleAsync(new UndoOrderMarkCommand(order.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        notifications.Notifications.Should().Equal(other);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_AnUndonePickup_When_Undoing_Then_LeavesTheNotificationsAlone()
    {
        var order = OrderBuilder.Placed(DailyMenuBuilder.On(Monday, _soup), _soup, _clock);
        order.MarkPickedUp(_clock.ToCanteenClock().Today);
        var notifications = new FakeNotificationRepository(
            Notification.NoShowRecorded(order.StudentId, order.Id, Monday, null, _clock.GetUtcNow().UtcDateTime));

        await CreateHandler(order, notifications).HandleAsync(new UndoOrderMarkCommand(order.Id), CancellationToken.None);

        notifications.Notifications.Should().ContainSingle();
    }

    private UndoOrderMarkHandler CreateHandler(Order order, FakeNotificationRepository notifications) =>
        new(new FakeOrderRepository(order), notifications, _unitOfWork, _clock.ToCanteenClock());
}
