using CampusCanteen.Api.Features.MenuItems.DeleteMenuItem;
using CampusCanteen.Domain.Audit;
using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Tests.Features.MenuItems.DeleteMenuItem;

[Trait("Rule", "R45")]
public sealed class DeleteMenuItemAuditTests
{
    private readonly FakeAuditLogRepository _audit = new();

    [Fact]
    public async Task Given_ADishOnNoMenu_When_Deleting_Then_RecordsItsNameSoTheEntryOutlivesIt()
    {
        var soup = MenuItemBuilder.Active("Tomato soup");
        var menuItems = new FakeMenuItemRepository(soup);
        var handler = new DeleteMenuItemHandler(menuItems, new FakeDailyMenuRepository(), TestAudit.Trail(_audit), new FakeUnitOfWork());

        await handler.HandleAsync(new DeleteMenuItemCommand(soup.Id) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        menuItems.Items.Should().BeEmpty();
        var entry = _audit.Entries.Should().ContainSingle().Subject;
        entry.Action.Should().Be(AuditAction.DishDeleted);
        entry.TargetId.Should().Be(soup.Id);
        entry.TargetLabel.Should().Be("Tomato soup");
    }

    [Fact]
    public async Task Given_AnUnknownDish_When_Deleting_Then_ReturnsNotFoundAndRecordsNothing()
    {
        var handler = new DeleteMenuItemHandler(new FakeMenuItemRepository(), new FakeDailyMenuRepository(), TestAudit.Trail(_audit), new FakeUnitOfWork());

        var result = await handler.HandleAsync(new DeleteMenuItemCommand(Guid.CreateVersion7()) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Error.Code.Should().Be("MenuItem.NotFound");
        _audit.Entries.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_TheDishDeletedMeanwhile_When_Deleting_Then_ReturnsTheDeleteErrorAndRecordsNothing()
    {
        var soup = MenuItemBuilder.Active("Tomato soup");
        var menuItems = new FakeMenuItemRepository(soup) { NextDeleteError = MenuItemErrors.NotFound(soup.Id) };
        var unitOfWork = new FakeUnitOfWork();
        var handler = new DeleteMenuItemHandler(menuItems, new FakeDailyMenuRepository(), TestAudit.Trail(_audit), unitOfWork);

        var result = await handler.HandleAsync(new DeleteMenuItemCommand(soup.Id) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Error.Code.Should().Be("MenuItem.NotFound");
        _audit.Entries.Should().BeEmpty();
        unitOfWork.SaveCount.Should().Be(0);
    }
}
