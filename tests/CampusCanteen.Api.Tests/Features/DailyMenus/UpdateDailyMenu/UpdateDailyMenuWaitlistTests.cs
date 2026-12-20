using CampusCanteen.Api.Features.DailyMenus.UpdateDailyMenu;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.MenuItems;
using CampusCanteen.Domain.Notifications;
using CampusCanteen.Domain.Waitlists;

namespace CampusCanteen.Api.Tests.Features.DailyMenus.UpdateDailyMenu;

[Trait("Rule", "R41")]
public sealed class UpdateDailyMenuWaitlistTests
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    private readonly TestClock _clock = TestClock.MondayMorning();
    private readonly MenuItem _soup = MenuItemBuilder.Active("Ciorbă");
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeNotificationRepository _notifications = new();

    [Fact]
    public async Task Given_ASoldOutDishGivenMorePortions_When_SomeoneWaits_Then_TellsThemInTheSameSave()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        menu.ReservePortions(_soup.Id, 10);
        var waiting = WaitlistEntry.Join(Guid.CreateVersion7(), Monday, _soup.Id, _clock.GetUtcNow().UtcDateTime).Value;
        var waitlists = new FakeWaitlistRepository(waiting);
        var handler = new UpdateDailyMenuHandler(
            new FakeDailyMenuRepository(menu),
            new FakeMenuItemRepository(_soup),
            TestWaitlist.Notifier(waitlists, _notifications, _soup),
            TestAudit.Trail(),
            _unitOfWork,
            _clock.ToCanteenClock(),
            TestCanteenOptions.Default);
        var command = new UpdateDailyMenuCommand(menu.Id, [new NewMenuEntry(_soup.Id, 15)], [DailyMenuBuilder.Slot()]) { ByAccountId = TestAudit.Actor };

        var result = await handler.HandleAsync(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _notifications.Notifications.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            AccountId = waiting.StudentId,
            Kind = NotificationKind.DishBack,
            DishName = "Ciorbă",
        });
        waitlists.Entries.Should().BeEmpty();
        _unitOfWork.SaveCount.Should().Be(1);
    }
}
