using CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;
using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Tests.Features.DailyMenus.PublishDailyMenu;

public class PublishDailyMenuHandlerTests
{
    private static readonly DateOnly Today = new(2026, 11, 2);
    private static readonly DateOnly Tomorrow = new(2026, 11, 3);

    [Fact]
    [Trait("Rule", "R9")]
    public async Task Given_ActiveDishesAndAFreeDate_When_Publishing_Then_StoresTheMenuSavesOnceAndReturnsIt()
    {
        var soup = MenuItemBuilder.Active("Tomato soup");
        var dailyMenus = new FakeDailyMenuRepository();
        var unitOfWork = new FakeUnitOfWork();
        var handler = Handler(dailyMenus, new FakeMenuItemRepository(soup), unitOfWork);

        var result = await handler.HandleAsync(Command(Tomorrow, soup.Id), CancellationToken.None);

        result.Value.Date.Should().Be(Tomorrow);
        result.Value.Entries.Should().ContainSingle().Which.PortionsLeft.Should().Be(10);
        dailyMenus.Menus.Should().ContainSingle().Which.Id.Should().Be(result.Value.Id);
        unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R9")]
    public async Task Given_PastDateAndUnknownDish_When_Publishing_Then_ReturnsTheDomainErrorFirst()
    {
        var dailyMenus = new FakeDailyMenuRepository();
        var handler = Handler(dailyMenus, new FakeMenuItemRepository(), new FakeUnitOfWork());

        var result = await handler.HandleAsync(Command(Today.AddDays(-1), Guid.CreateVersion7()), CancellationToken.None);

        result.Error.Code.Should().Be("DailyMenu.DateInPast");
        dailyMenus.Menus.Should().BeEmpty();
    }

    [Fact]
    [Trait("Rule", "R9")]
    public async Task Given_UnknownDish_When_Publishing_Then_ReturnsUnknownMenuItemAndStoresNothing()
    {
        var dailyMenus = new FakeDailyMenuRepository();
        var unknown = Guid.CreateVersion7();
        var handler = Handler(dailyMenus, new FakeMenuItemRepository(), new FakeUnitOfWork());

        var result = await handler.HandleAsync(Command(Tomorrow, unknown), CancellationToken.None);

        result.Error.Code.Should().Be("DailyMenu.UnknownMenuItem");
        result.Error.Message.Should().Contain(unknown.ToString());
        dailyMenus.Menus.Should().BeEmpty();
    }

    [Fact]
    [Trait("Rule", "R9")]
    public async Task Given_InactiveDish_When_Publishing_Then_ReturnsInactiveAndStoresNothing()
    {
        var soup = MenuItemBuilder.Active("Tomato soup");
        var oldSoup = MenuItemBuilder.Inactive("Lentil soup");
        var dailyMenus = new FakeDailyMenuRepository();
        var handler = Handler(dailyMenus, new FakeMenuItemRepository(soup, oldSoup), new FakeUnitOfWork());

        var result = await handler.HandleAsync(Command(Tomorrow, soup.Id, oldSoup.Id), CancellationToken.None);

        result.Error.Code.Should().Be("MenuItem.Inactive");
        dailyMenus.Menus.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_EmptyDishId_When_Publishing_Then_ReturnsMenuItemRequiredNotUnknownMenuItem()
    {
        var handler = Handler(new FakeDailyMenuRepository(), new FakeMenuItemRepository(), new FakeUnitOfWork());

        var result = await handler.HandleAsync(Command(Tomorrow, Guid.Empty), CancellationToken.None);

        result.Error.Code.Should().Be("DailyMenu.MenuItemRequired");
    }

    [Fact]
    [Trait("Rule", "R9")]
    public async Task Given_MenuAlreadyPublishedForTheDate_When_Publishing_Then_ReturnsAlreadyPublishedAndDoesNotSave()
    {
        var soup = MenuItemBuilder.Active("Tomato soup");
        var dailyMenus = new FakeDailyMenuRepository(DailyMenuBuilder.On(Tomorrow, soup.Id));
        var unitOfWork = new FakeUnitOfWork();
        var handler = Handler(dailyMenus, new FakeMenuItemRepository(soup), unitOfWork);

        var result = await handler.HandleAsync(Command(Tomorrow, soup.Id), CancellationToken.None);

        result.Error.Code.Should().Be("DailyMenu.AlreadyPublished");
        dailyMenus.Menus.Should().ContainSingle();
        unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R5")]
    public async Task Given_SaveFails_When_Publishing_Then_ReturnsTheSaveError()
    {
        var soup = MenuItemBuilder.Active("Tomato soup");
        var unitOfWork = new FakeUnitOfWork { NextSaveError = ConcurrencyErrors.Conflict };
        var handler = Handler(new FakeDailyMenuRepository(), new FakeMenuItemRepository(soup), unitOfWork);

        var result = await handler.HandleAsync(Command(Tomorrow, soup.Id), CancellationToken.None);

        result.Error.Code.Should().Be("Concurrency.Conflict");
    }

    [Fact]
    public async Task Given_NullCommand_When_Publishing_Then_Throws()
    {
        var handler = Handler(new FakeDailyMenuRepository(), new FakeMenuItemRepository(), new FakeUnitOfWork());

        var publish = () => handler.HandleAsync(null!, CancellationToken.None);

        await publish.Should().ThrowAsync<ArgumentNullException>();
    }

    private static PublishDailyMenuHandler Handler(FakeDailyMenuRepository dailyMenus, FakeMenuItemRepository menuItems, FakeUnitOfWork unitOfWork) =>
        new(dailyMenus, menuItems, TestAudit.Trail(), unitOfWork, TestClock.MondayMorning().ToCanteenClock(), TestCanteenOptions.Default);

    private static PublishDailyMenuCommand Command(DateOnly date, params Guid[] dishIds) =>
        new(date, [.. dishIds.Select(id => new NewMenuEntry(id, 10))], [DailyMenuBuilder.Slot()]) { ByAccountId = TestAudit.Actor };
}
