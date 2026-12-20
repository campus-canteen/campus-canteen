using CampusCanteen.Api.Features.MenuItems.DeleteMenuItem;

namespace CampusCanteen.Api.Tests.Features.MenuItems.DeleteMenuItem;

public class DeleteMenuItemHandlerTests
{
    private static readonly DateOnly Tomorrow = new(2026, 11, 3);

    [Fact]
    [Trait("Rule", "R13")]
    public async Task Given_DishOnAMenu_When_Deleting_Then_ReturnsInUseAndSavesNothing()
    {
        var soup = MenuItemBuilder.Active("Tomato soup");
        var menuItems = new FakeMenuItemRepository(soup);
        var dailyMenus = new FakeDailyMenuRepository(DailyMenuBuilder.On(Tomorrow, soup.Id));
        var unitOfWork = new FakeUnitOfWork();
        var handler = new DeleteMenuItemHandler(menuItems, dailyMenus, TestAudit.Trail(), unitOfWork);

        var result = await handler.HandleAsync(new DeleteMenuItemCommand(soup.Id) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Error.Code.Should().Be("MenuItem.InUse");
        menuItems.Items.Should().ContainSingle();
        unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R13")]
    public async Task Given_DishOnNoMenu_When_Deleting_Then_RemovesItAndSavesOnce()
    {
        var soup = MenuItemBuilder.Active("Tomato soup");
        var menuItems = new FakeMenuItemRepository(soup);
        var unitOfWork = new FakeUnitOfWork();
        var handler = new DeleteMenuItemHandler(menuItems, new FakeDailyMenuRepository(), TestAudit.Trail(), unitOfWork);

        var result = await handler.HandleAsync(new DeleteMenuItemCommand(soup.Id) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        menuItems.Items.Should().BeEmpty();
        unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_UnknownId_When_Deleting_Then_ReturnsNotFoundAndDoesNotSave()
    {
        var unitOfWork = new FakeUnitOfWork();
        var handler = new DeleteMenuItemHandler(new FakeMenuItemRepository(), new FakeDailyMenuRepository(), TestAudit.Trail(), unitOfWork);

        var result = await handler.HandleAsync(new DeleteMenuItemCommand(Guid.CreateVersion7()) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Error.Code.Should().Be("MenuItem.NotFound");
        unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R5")]
    public async Task Given_SaveFails_When_Deleting_Then_ReturnsTheSaveError()
    {
        var soup = MenuItemBuilder.Active("Tomato soup");
        var unitOfWork = new FakeUnitOfWork { NextSaveError = ConcurrencyErrors.Conflict };
        var handler = new DeleteMenuItemHandler(new FakeMenuItemRepository(soup), new FakeDailyMenuRepository(), TestAudit.Trail(), unitOfWork);

        var result = await handler.HandleAsync(new DeleteMenuItemCommand(soup.Id) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Error.Code.Should().Be("Concurrency.Conflict");
    }

    [Fact]
    public async Task Given_NullCommand_When_Deleting_Then_Throws()
    {
        var handler = new DeleteMenuItemHandler(new FakeMenuItemRepository(), new FakeDailyMenuRepository(), TestAudit.Trail(), new FakeUnitOfWork());

        var delete = () => handler.HandleAsync(null!, CancellationToken.None);

        await delete.Should().ThrowAsync<ArgumentNullException>();
    }
}
