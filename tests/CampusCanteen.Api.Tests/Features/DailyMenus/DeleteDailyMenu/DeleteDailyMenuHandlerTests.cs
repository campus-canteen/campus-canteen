using CampusCanteen.Api.Features.DailyMenus.DeleteDailyMenu;

namespace CampusCanteen.Api.Tests.Features.DailyMenus.DeleteDailyMenu;

public class DeleteDailyMenuHandlerTests
{
    private static readonly DateOnly Today = new(2026, 11, 2);
    private static readonly DateOnly Tomorrow = new(2026, 11, 3);
    private static readonly Guid Soup = Guid.Parse("01a10000-0000-7000-8000-000000000001");

    [Fact]
    public async Task Given_FutureMenuWithoutOrders_When_Deleting_Then_RemovesItAndSavesOnce()
    {
        var menu = DailyMenuBuilder.On(Tomorrow, Soup);
        var dailyMenus = new FakeDailyMenuRepository(menu);
        var unitOfWork = new FakeUnitOfWork();
        var handler = Handler(dailyMenus, unitOfWork, TestClock.MondayMorning());

        var result = await handler.HandleAsync(new DeleteDailyMenuCommand(menu.Id) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        dailyMenus.Menus.Should().BeEmpty();
        unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_UnknownId_When_Deleting_Then_ReturnsNotFound()
    {
        var handler = Handler(new FakeDailyMenuRepository(), new FakeUnitOfWork(), TestClock.MondayMorning());

        var result = await handler.HandleAsync(new DeleteDailyMenuCommand(Guid.CreateVersion7()) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Error.Code.Should().Be("DailyMenu.NotFound");
    }

    [Fact]
    [Trait("Rule", "R14")]
    public async Task Given_TodaysMenuAfterTheCutoff_When_Deleting_Then_ReturnsLockedAndKeepsIt()
    {
        var menu = DailyMenuBuilder.On(Today, Soup);
        var dailyMenus = new FakeDailyMenuRepository(menu);
        var clock = TestClock.MondayMorning();
        clock.Advance(TimeSpan.FromHours(1));
        var handler = Handler(dailyMenus, new FakeUnitOfWork(), clock);

        var result = await handler.HandleAsync(new DeleteDailyMenuCommand(menu.Id) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Error.Code.Should().Be("DailyMenu.Locked");
        dailyMenus.Menus.Should().ContainSingle();
    }

    [Fact]
    [Trait("Rule", "R14")]
    public async Task Given_MenuWithOrders_When_Deleting_Then_ReturnsInUseAndKeepsIt()
    {
        var menu = DailyMenuBuilder.On(Tomorrow, Soup);
        menu.ReservePortions(Soup, 1);
        var dailyMenus = new FakeDailyMenuRepository(menu);
        var handler = Handler(dailyMenus, new FakeUnitOfWork(), TestClock.MondayMorning());

        var result = await handler.HandleAsync(new DeleteDailyMenuCommand(menu.Id) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Error.Code.Should().Be("DailyMenu.InUse");
        dailyMenus.Menus.Should().ContainSingle();
    }

    [Fact]
    public async Task Given_StoreRefusesTheDelete_When_Deleting_Then_ReturnsTheStoreErrorAndDoesNotSave()
    {
        var menu = DailyMenuBuilder.On(Tomorrow, Soup);
        var dailyMenus = new FakeDailyMenuRepository(menu) { NextDeleteError = ConcurrencyErrors.Conflict };
        var unitOfWork = new FakeUnitOfWork();
        var handler = Handler(dailyMenus, unitOfWork, TestClock.MondayMorning());

        var result = await handler.HandleAsync(new DeleteDailyMenuCommand(menu.Id) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Error.Code.Should().Be("Concurrency.Conflict");
        unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R5")]
    public async Task Given_SaveFails_When_Deleting_Then_ReturnsTheSaveError()
    {
        var menu = DailyMenuBuilder.On(Tomorrow, Soup);
        var unitOfWork = new FakeUnitOfWork { NextSaveError = ConcurrencyErrors.Conflict };
        var handler = Handler(new FakeDailyMenuRepository(menu), unitOfWork, TestClock.MondayMorning());

        var result = await handler.HandleAsync(new DeleteDailyMenuCommand(menu.Id) { ByAccountId = TestAudit.Actor }, CancellationToken.None);

        result.Error.Code.Should().Be("Concurrency.Conflict");
    }

    [Fact]
    public async Task Given_NullCommand_When_Deleting_Then_Throws()
    {
        var handler = Handler(new FakeDailyMenuRepository(), new FakeUnitOfWork(), TestClock.MondayMorning());

        var delete = () => handler.HandleAsync(null!, CancellationToken.None);

        await delete.Should().ThrowAsync<ArgumentNullException>();
    }

    private static DeleteDailyMenuHandler Handler(FakeDailyMenuRepository dailyMenus, FakeUnitOfWork unitOfWork, TestClock clock) =>
        new(dailyMenus, TestAudit.Trail(), unitOfWork, clock.ToCanteenClock());
}
