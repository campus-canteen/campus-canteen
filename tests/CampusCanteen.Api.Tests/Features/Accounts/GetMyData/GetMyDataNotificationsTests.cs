using System.Text.Json;

using CampusCanteen.Api.Features.Accounts.GetMyData;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Notifications;
using CampusCanteen.Domain.Waitlists;

namespace CampusCanteen.Api.Tests.Features.Accounts.GetMyData;

[Trait("Decision", "D70")]
public class GetMyDataNotificationsTests
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    private readonly TestClock _clock = TestClock.MondayMorning();
    private readonly Account _student = AccountBuilder.With("ana@info.uaic.ro");

    [Fact]
    public async Task Given_NotificationsAWaitlistAndEmailChoices_When_Exporting_Then_TheFileHoldsThem()
    {
        var now = _clock.GetUtcNow().UtcDateTime;
        var dish = Guid.CreateVersion7();
        _student.ChangeProfile(new ProfileChange(null, null, null, NotificationKind.CutoffReminder));
        var row = new NotificationRow(
            Guid.CreateVersion7(), NotificationKind.DishBack, now, null, new NotificationDetails(Monday, dish, "Ciorbă", null, null));
        var notifications = new FakeNotificationsReader(new NotificationsPage([row], 1, 1));
        var waitlists = new FakeWaitlistRepository(WaitlistEntry.Join(_student.Id, Monday, dish, now).Value);
        var handler = new GetMyDataHandler(
            new FakeAccountRepository(_student),
            new FakeStudentOrdersReader(),
            new FakeCartRepository(),
            new FakeWalletHistoryReader(),
            notifications,
            waitlists,
            new FakeFavouriteDishRepository(),
            new FakeAccountSessionRepository(), _clock.ToCanteenClock());

        var result = await handler.HandleAsync(new GetMyDataQuery(_student.Id), CancellationToken.None);

        notifications.LastRequest.Should().Be((_student.Id, 0, int.MaxValue));
        var json = JsonElement.Parse(result.Value.ToBytes());
        json.GetProperty("account").GetProperty("emailNotifications")[0].GetString().Should().Be("CutoffReminder");
        var notification = json.GetProperty("notifications")[0];
        notification.GetProperty("kind").GetString().Should().Be("DishBack");
        notification.GetProperty("details").GetProperty("dishName").GetString().Should().Be("Ciorbă");
        json.GetProperty("waitlist")[0].GetProperty("menuItemId").GetGuid().Should().Be(dish);
    }
}
