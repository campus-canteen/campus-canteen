using CampusCanteen.Api.Features.DailyMenus.UpdateDailyMenu;
using CampusCanteen.Domain.Audit;
using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Tests.Features.DailyMenus.UpdateDailyMenu;

[Trait("Rule", "R45")]
public sealed class UpdateDailyMenuAuditTests
{
    private readonly FakeAuditLogRepository _audit = new();
    private readonly Domain.MenuItems.MenuItem _soup = MenuItemBuilder.Active("Tomato soup");

    [Fact]
    public async Task Given_AnOpenMenu_When_Updating_Then_RecordsItsDate()
    {
        var menu = DailyMenuBuilder.On(new DateOnly(2026, 11, 3), _soup.Id);

        await Handler(menu, TestClock.MondayMorning()).HandleAsync(Command(menu), CancellationToken.None);

        var entry = _audit.Entries.Should().ContainSingle().Subject;
        entry.Action.Should().Be(AuditAction.MenuChanged);
        entry.TargetId.Should().Be(menu.Id);
        entry.TargetLabel.Should().Be("2026-11-03");
    }

    [Fact]
    public async Task Given_ALockedMenu_When_Updating_Then_RecordsNothing()
    {
        var menu = DailyMenuBuilder.On(new DateOnly(2026, 11, 2), _soup.Id);

        await Handler(menu, TestClock.AtLocal(2026, 11, 2, 11, 0)).HandleAsync(Command(menu), CancellationToken.None);

        _audit.Entries.Should().BeEmpty();
    }

    private UpdateDailyMenuHandler Handler(DailyMenu menu, TestClock clock) =>
        new(new FakeDailyMenuRepository(menu), new FakeMenuItemRepository(_soup), TestWaitlist.Notifier(), TestAudit.Trail(_audit, clock),
            new FakeUnitOfWork(), clock.ToCanteenClock(), TestCanteenOptions.Default);

    private UpdateDailyMenuCommand Command(DailyMenu menu) =>
        new(menu.Id, [new NewMenuEntry(_soup.Id, 12)], [DailyMenuBuilder.Slot()]) { ByAccountId = TestAudit.Actor };
}
