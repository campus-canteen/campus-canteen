using CampusCanteen.Api.Features.DailyMenus.UpdateDailyMenu;
using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Tests.Features.DailyMenus.UpdateDailyMenu;

public class UpdateDailyMenuHandlerTests
{
    private static readonly DateOnly Today = new(2026, 11, 2);
    private static readonly DateOnly Tomorrow = new(2026, 11, 3);

    [Fact]
    public async Task Given_FutureMenu_When_ChangingAPortionTotal_Then_UpdatesItSavesOnceAndReturnsIt()
    {
        var soup = MenuItemBuilder.Active("Tomato soup");
        var menu = DailyMenuBuilder.On(Tomorrow, soup.Id);
        var unitOfWork = new FakeUnitOfWork();
        var handler = Handler(new FakeDailyMenuRepository(menu), new FakeMenuItemRepository(soup), unitOfWork, TestClock.MondayMorning());

        var result = await handler.HandleAsync(Command(menu.Id, (soup.Id, 25)), CancellationToken.None);

        result.Value.Entries.Should().ContainSingle().Which.PortionsTotal.Should().Be(25);
        menu.Entries[0].PortionsTotal.Should().Be(25);
        unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_UnknownId_When_Updating_Then_ReturnsNotFound()
    {
        var handler = Handler(new FakeDailyMenuRepository(), new FakeMenuItemRepository(), new FakeUnitOfWork(), TestClock.MondayMorning());

        var result = await handler.HandleAsync(Command(Guid.CreateVersion7(), (Guid.CreateVersion7(), 10)), CancellationToken.None);

        result.Error.Code.Should().Be("DailyMenu.NotFound");
    }

    [Fact]
    [Trait("Rule", "R14")]
    public async Task Given_TodaysMenuBeforeTheCutoff_When_Updating_Then_Succeeds()
    {
        var soup = MenuItemBuilder.Active("Tomato soup");
        var menu = DailyMenuBuilder.On(Today, soup.Id);
        var clock = TestClock.AtLocal(2026, 11, 2, 9, 59);
        var handler = Handler(new FakeDailyMenuRepository(menu), new FakeMenuItemRepository(soup), new FakeUnitOfWork(), clock);

        var result = await handler.HandleAsync(Command(menu.Id, (soup.Id, 12)), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    [Trait("Rule", "R14")]
    public async Task Given_TodaysMenuAtTheCutoff_When_Updating_Then_ReturnsLockedAndChangesNothing()
    {
        var soup = MenuItemBuilder.Active("Tomato soup");
        var menu = DailyMenuBuilder.On(Today, soup.Id);
        var clock = TestClock.AtLocal(2026, 11, 2, 10, 0);
        var unitOfWork = new FakeUnitOfWork();
        var handler = Handler(new FakeDailyMenuRepository(menu), new FakeMenuItemRepository(soup), unitOfWork, clock);

        var result = await handler.HandleAsync(Command(menu.Id, (soup.Id, 12)), CancellationToken.None);

        result.Error.Code.Should().Be("DailyMenu.Locked");
        menu.Entries[0].PortionsTotal.Should().Be(10);
        unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R9")]
    public async Task Given_NewInactiveDish_When_AddingIt_Then_ReturnsInactiveAndChangesNothing()
    {
        var soup = MenuItemBuilder.Active("Tomato soup");
        var oldSoup = MenuItemBuilder.Inactive("Lentil soup");
        var menu = DailyMenuBuilder.On(Tomorrow, soup.Id);
        var handler = Handler(new FakeDailyMenuRepository(menu), new FakeMenuItemRepository(soup, oldSoup), new FakeUnitOfWork(), TestClock.MondayMorning());

        var result = await handler.HandleAsync(Command(menu.Id, (soup.Id, 10), (oldSoup.Id, 5)), CancellationToken.None);

        result.Error.Code.Should().Be("MenuItem.Inactive");
        menu.Entries.Should().ContainSingle();
    }

    [Fact]
    [Trait("Rule", "R9")]
    public async Task Given_NewUnknownDish_When_AddingIt_Then_ReturnsUnknownMenuItem()
    {
        var soup = MenuItemBuilder.Active("Tomato soup");
        var menu = DailyMenuBuilder.On(Tomorrow, soup.Id);
        var handler = Handler(new FakeDailyMenuRepository(menu), new FakeMenuItemRepository(soup), new FakeUnitOfWork(), TestClock.MondayMorning());

        var result = await handler.HandleAsync(Command(menu.Id, (soup.Id, 10), (Guid.CreateVersion7(), 5)), CancellationToken.None);

        result.Error.Code.Should().Be("DailyMenu.UnknownMenuItem");
    }

    [Fact]
    [Trait("Rule", "R9")]
    public async Task Given_DishDeactivatedAfterPublishing_When_KeepingItOnTheMenu_Then_Succeeds()
    {
        var soup = MenuItemBuilder.Active("Tomato soup");
        var menu = DailyMenuBuilder.On(Tomorrow, soup.Id);
        soup.SetActive(false);
        var handler = Handler(new FakeDailyMenuRepository(menu), new FakeMenuItemRepository(soup), new FakeUnitOfWork(), TestClock.MondayMorning());

        var result = await handler.HandleAsync(Command(menu.Id, (soup.Id, 15)), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Given_ZeroPortions_When_Updating_Then_ReturnsInvalidPortionsAndDoesNotSave()
    {
        var soup = MenuItemBuilder.Active("Tomato soup");
        var menu = DailyMenuBuilder.On(Tomorrow, soup.Id);
        var unitOfWork = new FakeUnitOfWork();
        var handler = Handler(new FakeDailyMenuRepository(menu), new FakeMenuItemRepository(soup), unitOfWork, TestClock.MondayMorning());

        var result = await handler.HandleAsync(Command(menu.Id, (soup.Id, 0)), CancellationToken.None);

        result.Error.Code.Should().Be("DailyMenu.InvalidPortions");
        unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    public async Task Given_StoreRefusesTheUpdate_When_Updating_Then_ReturnsTheStoreErrorAndDoesNotSave()
    {
        var soup = MenuItemBuilder.Active("Tomato soup");
        var menu = DailyMenuBuilder.On(Tomorrow, soup.Id);
        var dailyMenus = new FakeDailyMenuRepository(menu) { NextUpdateError = ConcurrencyErrors.Conflict };
        var unitOfWork = new FakeUnitOfWork();
        var handler = Handler(dailyMenus, new FakeMenuItemRepository(soup), unitOfWork, TestClock.MondayMorning());

        var result = await handler.HandleAsync(Command(menu.Id, (soup.Id, 12)), CancellationToken.None);

        result.Error.Code.Should().Be("Concurrency.Conflict");
        unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R5")]
    public async Task Given_SaveFails_When_Updating_Then_ReturnsTheSaveError()
    {
        var soup = MenuItemBuilder.Active("Tomato soup");
        var menu = DailyMenuBuilder.On(Tomorrow, soup.Id);
        var unitOfWork = new FakeUnitOfWork { NextSaveError = ConcurrencyErrors.Conflict };
        var handler = Handler(new FakeDailyMenuRepository(menu), new FakeMenuItemRepository(soup), unitOfWork, TestClock.MondayMorning());

        var result = await handler.HandleAsync(Command(menu.Id, (soup.Id, 12)), CancellationToken.None);

        result.Error.Code.Should().Be("Concurrency.Conflict");
    }

    [Fact]
    public async Task Given_NullCommand_When_Updating_Then_Throws()
    {
        var handler = Handler(new FakeDailyMenuRepository(), new FakeMenuItemRepository(), new FakeUnitOfWork(), TestClock.MondayMorning());

        var update = () => handler.HandleAsync(null!, CancellationToken.None);

        await update.Should().ThrowAsync<ArgumentNullException>();
    }

    private static UpdateDailyMenuHandler Handler(
        FakeDailyMenuRepository dailyMenus,
        FakeMenuItemRepository menuItems,
        FakeUnitOfWork unitOfWork,
        TestClock clock) =>
        new(dailyMenus, menuItems, TestWaitlist.Notifier(), TestAudit.Trail(), unitOfWork, clock.ToCanteenClock(), TestCanteenOptions.Default);

    private static UpdateDailyMenuCommand Command(Guid menuId, params (Guid Dish, int Portions)[] entries) =>
        new(menuId, [.. entries.Select(entry => new NewMenuEntry(entry.Dish, entry.Portions))], [DailyMenuBuilder.Slot()]) { ByAccountId = TestAudit.Actor };

    [Fact]
    [Trait("Rule", "R9")]
    public async Task Given_TwoDishesOneDeactivatedAfterPublishing_When_KeepingBoth_Then_Succeeds()
    {
        var soup = MenuItemBuilder.Active("Tomato soup");
        var pasta = MenuItemBuilder.Active("Pasta");
        var menu = DailyMenuBuilder.On(Tomorrow, soup.Id, pasta.Id);
        pasta.SetActive(false);
        var handler = Handler(new FakeDailyMenuRepository(menu), new FakeMenuItemRepository(soup, pasta), new FakeUnitOfWork(), TestClock.MondayMorning());

        var result = await handler.HandleAsync(Command(menu.Id, (soup.Id, 15), (pasta.Id, 10)), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
    }
}
