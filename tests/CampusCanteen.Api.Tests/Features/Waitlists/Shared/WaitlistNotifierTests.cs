using CampusCanteen.Api.Features.Waitlists.Shared;
using CampusCanteen.Domain.MenuItems;
using CampusCanteen.Domain.Notifications;
using CampusCanteen.Domain.Waitlists;

namespace CampusCanteen.Api.Tests.Features.Waitlists.Shared;

[Trait("Rule", "R41")]
public sealed class WaitlistNotifierTests
{
    private static readonly DateOnly Monday = new(2026, 11, 2);
    private static readonly DateTime Now = new(2026, 11, 2, 7, 30, 0, DateTimeKind.Utc);

    private readonly MenuItem _soup = MenuItemBuilder.Active("Ciorbă");
    private readonly MenuItem _pasta = MenuItemBuilder.Active("Paste");
    private readonly FakeNotificationRepository _notifications = new();

    [Fact]
    public async Task Given_ASoldOutDishBack_When_Notifying_Then_TellsEveryoneWaitingThatDayAndEmptiesItsList()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id, _pasta.Id);
        menu.ReservePortions(_soup.Id, 10);
        var soldOut = WaitlistNotifier.SoldOut(menu);
        var ana = Join(Guid.CreateVersion7(), Monday, _soup.Id);
        var dan = Join(Guid.CreateVersion7(), Monday, _soup.Id);
        var tomorrow = Join(Guid.CreateVersion7(), Monday.AddDays(1), _soup.Id);
        var waitlists = new FakeWaitlistRepository(ana, dan, tomorrow);
        menu.ReleasePortions(_soup.Id, 1);

        await TestWaitlist.Notifier(waitlists, _notifications, _soup, _pasta).NotifyDishesBackAsync(menu, soldOut, Now, CancellationToken.None);

        _notifications.Notifications.Select(n => n.AccountId).Should().BeEquivalentTo([ana.StudentId, dan.StudentId]);
        _notifications.Notifications.Should().AllSatisfy(n =>
        {
            n.Kind.Should().Be(NotificationKind.DishBack);
            n.DishName.Should().Be("Ciorbă");
            n.MenuDate.Should().Be(Monday);
            n.CreatedAtUtc.Should().Be(Now);
        });
        waitlists.Entries.Should().Equal(tomorrow);
    }

    [Fact]
    public async Task Given_ADishStillSoldOut_When_Notifying_Then_TellsNobody()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        menu.ReservePortions(_soup.Id, 10);
        var waitlists = new FakeWaitlistRepository(Join(Guid.CreateVersion7(), Monday, _soup.Id));

        await TestWaitlist.Notifier(waitlists, _notifications, _soup).NotifyDishesBackAsync(menu, WaitlistNotifier.SoldOut(menu), Now, CancellationToken.None);

        _notifications.Notifications.Should().BeEmpty();
        waitlists.Entries.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_ADishThatWasNeverSoldOut_When_PortionsComeBack_Then_TellsNobody()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        menu.ReservePortions(_soup.Id, 5);
        var soldOut = WaitlistNotifier.SoldOut(menu);
        var waitlists = new FakeWaitlistRepository(Join(Guid.CreateVersion7(), Monday, _soup.Id));
        menu.ReleasePortions(_soup.Id, 5);

        await TestWaitlist.Notifier(waitlists, _notifications, _soup).NotifyDishesBackAsync(menu, soldOut, Now, CancellationToken.None);

        _notifications.Notifications.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_NobodyWaiting_When_ADishComesBack_Then_TellsNobody()
    {
        var menu = DailyMenuBuilder.On(Monday, _soup.Id);
        menu.ReservePortions(_soup.Id, 10);
        var soldOut = WaitlistNotifier.SoldOut(menu);
        menu.ReleasePortions(_soup.Id, 2);

        await TestWaitlist.Notifier(new FakeWaitlistRepository(), _notifications, _soup).NotifyDishesBackAsync(menu, soldOut, Now, CancellationToken.None);

        _notifications.Notifications.Should().BeEmpty();
    }

    private static WaitlistEntry Join(Guid student, DateOnly day, Guid dish) => WaitlistEntry.Join(student, day, dish, Now).Value;
}
