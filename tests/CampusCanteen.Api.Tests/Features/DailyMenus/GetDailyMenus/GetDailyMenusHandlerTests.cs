using CampusCanteen.Api.Features.DailyMenus.GetDailyMenus;
using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.Tests.Features.DailyMenus.GetDailyMenus;

public class GetDailyMenusHandlerTests
{
    private readonly DailyMenu _tuesday = DailyMenuBuilder.On(new DateOnly(2026, 11, 3), Guid.CreateVersion7());
    private readonly DailyMenu _wednesday = DailyMenuBuilder.On(new DateOnly(2026, 11, 4), Guid.CreateVersion7());
    private readonly DailyMenu _thursday = DailyMenuBuilder.On(new DateOnly(2026, 11, 5), Guid.CreateVersion7());

    [Fact]
    public async Task Given_ARange_When_Listing_Then_ReturnsTheMenusInsideItOrderedByDate()
    {
        var handler = new GetDailyMenusHandler(new FakeDailyMenuRepository(_thursday, _tuesday, _wednesday), TestCanteenOptions.Default);

        var result = await handler.HandleAsync(new GetDailyMenusQuery(new DateOnly(2026, 11, 3), new DateOnly(2026, 11, 4)), CancellationToken.None);

        result.Value.Items.Select(menu => menu.Id).Should().Equal(_tuesday.Id, _wednesday.Id);
    }

    [Fact]
    [Trait("Rule", "R29")]
    public async Task Given_ALargerShareInTheSettings_When_Listing_Then_EachDishHasTheMostOneOrderMayHold()
    {
        var handler = new GetDailyMenusHandler(new FakeDailyMenuRepository(_tuesday), TestCanteenOptions.WithShare(50));

        var result = await handler.HandleAsync(new GetDailyMenusQuery(null, null), CancellationToken.None);

        result.Value.Items.Single().Entries.Single().MaxPerOrder.Should().Be(5);
    }

    [Fact]
    public async Task Given_NoBounds_When_Listing_Then_ReturnsEveryMenu()
    {
        var handler = new GetDailyMenusHandler(new FakeDailyMenuRepository(_thursday, _tuesday, _wednesday), TestCanteenOptions.Default);

        var result = await handler.HandleAsync(new GetDailyMenusQuery(null, null), CancellationToken.None);

        result.Value.Items.Should().HaveCount(3);
    }

    [Fact]
    public async Task Given_FromAfterTo_When_Listing_Then_ReturnsInvalidDateRange()
    {
        var handler = new GetDailyMenusHandler(new FakeDailyMenuRepository(_tuesday), TestCanteenOptions.Default);

        var result = await handler.HandleAsync(new GetDailyMenusQuery(new DateOnly(2026, 11, 5), new DateOnly(2026, 11, 3)), CancellationToken.None);

        result.Error.Code.Should().Be("DailyMenu.InvalidDateRange");
    }

    [Fact]
    public async Task Given_NullQuery_When_Listing_Then_Throws()
    {
        var handler = new GetDailyMenusHandler(new FakeDailyMenuRepository(), TestCanteenOptions.Default);

        var list = () => handler.HandleAsync(null!, CancellationToken.None);

        await list.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public async Task Given_FromEqualToTo_When_Listing_Then_ReturnsThatDaysMenu()
    {
        var handler = new GetDailyMenusHandler(new FakeDailyMenuRepository(_thursday, _tuesday, _wednesday), TestCanteenOptions.Default);

        var result = await handler.HandleAsync(new GetDailyMenusQuery(_tuesday.Date, _tuesday.Date), CancellationToken.None);

        result.Value.Items.Should().ContainSingle().Which.Id.Should().Be(_tuesday.Id);
    }
}
