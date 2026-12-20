using CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;
using CampusCanteen.Domain.Audit;
using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Tests.Features.DailyMenus.PublishDailyMenu;

[Trait("Rule", "R45")]
public sealed class PublishDailyMenuAuditTests
{
    private static readonly DateOnly Tuesday = new(2026, 11, 3);
    private readonly FakeAuditLogRepository _audit = new();

    [Fact]
    public async Task Given_ANewMenu_When_Publishing_Then_RecordsItsDate()
    {
        var soup = MenuItemBuilder.Active("Tomato soup");
        var handler = Handler(new FakeDailyMenuRepository(), soup);

        var result = await handler.HandleAsync(Command(soup.Id), CancellationToken.None);

        var entry = _audit.Entries.Should().ContainSingle().Subject;
        entry.Action.Should().Be(AuditAction.MenuPublished);
        entry.TargetId.Should().Be(result.Value.Id);
        entry.TargetLabel.Should().Be("2026-11-03");
    }

    [Fact]
    public async Task Given_AMenuAlreadyOnTheDate_When_Publishing_Then_RecordsNothing()
    {
        var soup = MenuItemBuilder.Active("Tomato soup");
        var handler = Handler(new FakeDailyMenuRepository(DailyMenuBuilder.On(Tuesday, soup.Id)), soup);

        await handler.HandleAsync(Command(soup.Id), CancellationToken.None);

        _audit.Entries.Should().BeEmpty();
    }

    private PublishDailyMenuHandler Handler(FakeDailyMenuRepository dailyMenus, params Domain.MenuItems.MenuItem[] dishes) =>
        new(dailyMenus, new FakeMenuItemRepository(dishes), TestAudit.Trail(_audit), new FakeUnitOfWork(),
            TestClock.MondayMorning().ToCanteenClock(), TestCanteenOptions.Default);

    private static PublishDailyMenuCommand Command(Guid dishId) =>
        new(Tuesday, [new NewMenuEntry(dishId, 10)], [DailyMenuBuilder.Slot()]) { ByAccountId = TestAudit.Actor };
}
