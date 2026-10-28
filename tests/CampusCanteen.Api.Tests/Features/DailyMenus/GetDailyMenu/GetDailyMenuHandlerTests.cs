using CampusCanteen.Api.Features.DailyMenus.GetDailyMenu;

namespace CampusCanteen.Api.Tests.Features.DailyMenus.GetDailyMenu;

public class GetDailyMenuHandlerTests
{
    private static readonly DateOnly Tomorrow = new(2026, 11, 3);

    [Fact]
    public async Task Given_MenuOnTheDate_When_GettingByDate_Then_ReturnsIt()
    {
        var menu = DailyMenuBuilder.On(Tomorrow, Guid.CreateVersion7());
        var handler = new GetDailyMenuHandler(new FakeDailyMenuRepository(menu));

        var result = await handler.HandleAsync(new GetDailyMenuQuery(Tomorrow), CancellationToken.None);

        result.Value.Id.Should().Be(menu.Id);
        result.Value.Date.Should().Be(Tomorrow);
    }

    [Fact]
    public async Task Given_NoMenuOnTheDate_When_GettingByDate_Then_ReturnsNotFound()
    {
        var handler = new GetDailyMenuHandler(new FakeDailyMenuRepository());

        var result = await handler.HandleAsync(new GetDailyMenuQuery(Tomorrow), CancellationToken.None);

        result.Error.Code.Should().Be("DailyMenu.NotFound");
    }

    [Fact]
    public async Task Given_NullQuery_When_GettingByDate_Then_Throws()
    {
        var handler = new GetDailyMenuHandler(new FakeDailyMenuRepository());

        var get = () => handler.HandleAsync(null!, CancellationToken.None);

        await get.Should().ThrowAsync<ArgumentNullException>();
    }
}
