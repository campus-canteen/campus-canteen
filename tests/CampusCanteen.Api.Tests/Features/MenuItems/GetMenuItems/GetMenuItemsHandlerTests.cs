using CampusCanteen.Api.Features.MenuItems.GetMenuItems;
using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.Tests.Features.MenuItems.GetMenuItems;

public class GetMenuItemsHandlerTests
{
    private readonly MenuItem _soup = MenuItem.Create("Tomato soup", "Soup", Price.Create(10m).Value).Value;
    private readonly MenuItem _oldSoup = MenuItem.Create("Lentil soup", "Soup", Price.Create(9m).Value, isActive: false).Value;
    private readonly MenuItem _pasta = MenuItem.Create("Pasta", "Main", Price.Create(20m).Value).Value;

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Given_NoCategoryFilter_When_Listing_Then_ReturnsEveryDishOrderedByName(string? category)
    {
        var handler = new GetMenuItemsHandler(new FakeMenuItemRepository(_soup, _oldSoup, _pasta));

        var result = await handler.HandleAsync(new GetMenuItemsQuery(category, null), CancellationToken.None);

        result.Value.Items.Select(item => item.Name).Should().Equal("Lentil soup", "Pasta", "Tomato soup");
    }

    [Fact]
    public async Task Given_CategoryWithOtherCaseAndSpaces_When_Listing_Then_ReturnsOnlyThatCategory()
    {
        var handler = new GetMenuItemsHandler(new FakeMenuItemRepository(_soup, _oldSoup, _pasta));

        var result = await handler.HandleAsync(new GetMenuItemsQuery("  sOUP ", null), CancellationToken.None);

        result.Value.Items.Select(item => item.Name).Should().Equal("Lentil soup", "Tomato soup");
    }

    [Theory]
    [InlineData(true, "Pasta", "Tomato soup")]
    [InlineData(false, "Lentil soup")]
    public async Task Given_ActiveFilter_When_Listing_Then_ReturnsOnlyMatchingDishes(bool isActive, params string[] expected)
    {
        var handler = new GetMenuItemsHandler(new FakeMenuItemRepository(_soup, _oldSoup, _pasta));

        var result = await handler.HandleAsync(new GetMenuItemsQuery(null, isActive), CancellationToken.None);

        result.Value.Items.Select(item => item.Name).Should().Equal(expected);
    }

    [Fact]
    public async Task Given_CategoryAndActiveFilters_When_Listing_Then_AppliesBoth()
    {
        var handler = new GetMenuItemsHandler(new FakeMenuItemRepository(_soup, _oldSoup, _pasta));

        var result = await handler.HandleAsync(new GetMenuItemsQuery("Soup", true), CancellationToken.None);

        result.Value.Items.Should().ContainSingle().Which.Name.Should().Be("Tomato soup");
    }

    [Fact]
    public async Task Given_NullQuery_When_Listing_Then_Throws()
    {
        var handler = new GetMenuItemsHandler(new FakeMenuItemRepository());

        var list = () => handler.HandleAsync(null!, CancellationToken.None);

        await list.Should().ThrowAsync<ArgumentNullException>();
    }
}
