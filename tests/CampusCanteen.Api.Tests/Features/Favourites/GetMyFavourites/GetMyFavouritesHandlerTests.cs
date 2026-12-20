using CampusCanteen.Api.Features.Favourites.GetMyFavourites;
using CampusCanteen.Domain.Favourites;

namespace CampusCanteen.Api.Tests.Features.Favourites.GetMyFavourites;

[Trait("Rule", "R43")]
public sealed class GetMyFavouritesHandlerTests
{
    private static readonly DateTime Now = new(2026, 11, 2, 7, 30, 0, DateTimeKind.Utc);

    private readonly Guid _student = Guid.CreateVersion7();

    [Fact]
    public async Task Given_StarredDishes_When_Reading_Then_ReturnsThemNewestFirstWithTheirDishes()
    {
        var soup = MenuItemBuilder.Active("Soup");
        var cake = MenuItemBuilder.Inactive("Cake");
        var favourites = new FakeFavouriteDishRepository(
            FavouriteDish.Star(_student, soup.Id, Now).Value,
            FavouriteDish.Star(_student, cake.Id, Now.AddMinutes(1)).Value,
            FavouriteDish.Star(Guid.CreateVersion7(), soup.Id, Now).Value);
        var handler = new GetMyFavouritesHandler(favourites, new FakeMenuItemRepository(soup, cake));

        var result = await handler.HandleAsync(new GetMyFavouritesQuery(_student), CancellationToken.None);

        result.Value.Items.Should().Equal(
            new FavouriteDishResponse(cake.Id, "Cake", "Soup", 10m, false, Now.AddMinutes(1)),
            new FavouriteDishResponse(soup.Id, "Soup", "Soup", 10m, true, Now));
    }

    [Fact]
    public async Task Given_NothingStarred_When_Reading_Then_ReturnsAnEmptyList()
    {
        var handler = new GetMyFavouritesHandler(new FakeFavouriteDishRepository(), new FakeMenuItemRepository());

        var result = await handler.HandleAsync(new GetMyFavouritesQuery(_student), CancellationToken.None);

        result.Value.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Given_ADishDeletedBetweenTheReads_When_Reading_Then_LeavesItOut()
    {
        var soup = MenuItemBuilder.Active("Soup");
        var favourites = new FakeFavouriteDishRepository(
            FavouriteDish.Star(_student, soup.Id, Now).Value,
            FavouriteDish.Star(_student, Guid.CreateVersion7(), Now).Value);
        var handler = new GetMyFavouritesHandler(favourites, new FakeMenuItemRepository(soup));

        var result = await handler.HandleAsync(new GetMyFavouritesQuery(_student), CancellationToken.None);

        result.Value.Items.Should().ContainSingle().Which.MenuItemId.Should().Be(soup.Id);
    }
}
