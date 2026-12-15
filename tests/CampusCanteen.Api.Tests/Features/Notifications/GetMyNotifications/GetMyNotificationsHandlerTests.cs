using CampusCanteen.Api.Features.Notifications.GetMyNotifications;
using CampusCanteen.Domain.Notifications;

namespace CampusCanteen.Api.Tests.Features.Notifications.GetMyNotifications;

[Trait("Rule", "R39")]
public sealed class GetMyNotificationsHandlerTests
{
    private static readonly DateTime Now = new(2026, 11, 2, 7, 30, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Given_APage_When_Reading_Then_AsksForItsRowsAndMapsEachKindsValues()
    {
        var student = Guid.CreateVersion7();
        var order = Guid.CreateVersion7();
        var row = new NotificationRow(
            Guid.CreateVersion7(),
            NotificationKind.NoShowRecorded,
            Now,
            Now.AddMinutes(1),
            new NotificationDetails(new DateOnly(2026, 11, 2), null, null, order, 23.5m));
        var reader = new FakeNotificationsReader(new NotificationsPage([row], 41, 3));
        var handler = new GetMyNotificationsHandler(reader, TestCanteenOptions.Default);

        var result = await handler.HandleAsync(new GetMyNotificationsQuery(student, 3), CancellationToken.None);

        reader.LastRequest.Should().Be((student, 40, 20));
        result.Value.Should().BeEquivalentTo(new { Page = 3, PageSize = 20, TotalCount = 41, UnreadCount = 3 });
        result.Value.Items.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            row.Id,
            Kind = "NoShowRecorded",
            CreatedAtUtc = Now,
            IsRead = true,
            MenuDate = new DateOnly(2026, 11, 2),
            MenuItemId = (Guid?)null,
            DishName = (string?)null,
            OrderId = order,
            Amount = 23.5m,
        });
    }

    [Fact]
    public async Task Given_NoNotification_When_Reading_Then_ReturnsAnEmptyPage()
    {
        var handler = new GetMyNotificationsHandler(new FakeNotificationsReader(), TestCanteenOptions.Default);

        var result = await handler.HandleAsync(new GetMyNotificationsQuery(Guid.CreateVersion7(), 1), CancellationToken.None);

        result.Value.Items.Should().BeEmpty();
        result.Value.UnreadCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_APageBelowOne_When_Reading_Then_ReturnsInvalidPage()
    {
        var reader = new FakeNotificationsReader();
        var handler = new GetMyNotificationsHandler(reader, TestCanteenOptions.Default);

        var result = await handler.HandleAsync(new GetMyNotificationsQuery(Guid.CreateVersion7(), 0), CancellationToken.None);

        result.Error.Code.Should().Be("Notification.InvalidPage");
        reader.LastRequest.Should().BeNull();
    }
}
