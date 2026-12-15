using CampusCanteen.Api.Features.Waitlists.Shared;
using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>A <see cref="WaitlistNotifier"/> over fakes (D70), for handler tests that give portions back.</summary>
public static class TestWaitlist
{
    /// <summary>Nobody waits: the notifier tells nobody.</summary>
    public static WaitlistNotifier Notifier() => Notifier(new FakeWaitlistRepository(), new FakeNotificationRepository());

    /// <summary>The test's waitlist and notifications, with the dishes whose names a notification takes.</summary>
    public static WaitlistNotifier Notifier(FakeWaitlistRepository waitlists, FakeNotificationRepository notifications, params MenuItem[] dishes) =>
        new(waitlists, notifications, new FakeMenuItemRepository(dishes));
}
