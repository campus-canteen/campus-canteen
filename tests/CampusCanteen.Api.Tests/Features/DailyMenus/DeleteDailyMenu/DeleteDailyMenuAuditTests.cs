using CampusCanteen.Api.Features.DailyMenus.DeleteDailyMenu;
using CampusCanteen.Domain.Audit;
using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Tests.Features.DailyMenus.DeleteDailyMenu;

[Trait("Rule", "R45")]
public sealed class DeleteDailyMenuAuditTests
{
    private readonly FakeAuditLogRepository _audit = new();

    [Fact]
    public async Task Given_AMenuWithNoOrders_When_Deleting_Then_RecordsItsDateSoTheEntryOutlivesIt()
    {
        var menu = DailyMenuBuilder.On(new DateOnly(2026, 11, 3), Guid.CreateVersion7());
        var dailyMenus = new FakeDailyMenuRepository(menu);

        await Handler(dailyMenus).HandleAsync(new DeleteDailyMenuCommand(menu.Id) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        var entry = _audit.Entries.Should().ContainSingle().Subject;
        entry.Action.Should().Be(AuditAction.MenuDeleted);
        entry.TargetId.Should().Be(menu.Id);
        entry.TargetLabel.Should().Be("2026-11-03");
    }

    [Fact]
    public async Task Given_AMenuWithOrders_When_Deleting_Then_RecordsNothing()
    {
        var dishId = Guid.CreateVersion7();
        var menu = DailyMenuBuilder.On(new DateOnly(2026, 11, 3), dishId);
        menu.ReservePortions(dishId, 1);

        await Handler(new FakeDailyMenuRepository(menu)).HandleAsync(new DeleteDailyMenuCommand(menu.Id) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        _audit.Entries.Should().BeEmpty();
    }

    private DeleteDailyMenuHandler Handler(FakeDailyMenuRepository dailyMenus) =>
        new(dailyMenus, TestAudit.Trail(_audit), new FakeUnitOfWork(), TestClock.MondayMorning().ToCanteenClock());
}
