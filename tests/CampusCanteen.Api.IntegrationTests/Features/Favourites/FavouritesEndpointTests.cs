using System.Text.Json;

using CampusCanteen.Api.Features.Favourites.GetMyFavourites;
using CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;
using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.IntegrationTests.Features.Favourites;

/// <summary>Routes 61 to 63 over HTTP (R43): star a dish, read the stars back, unstar it; a deleted dish takes its stars.</summary>
[Trait("Rule", "R43")]
public sealed class FavouritesEndpointTests : IAsyncLifetime, IDisposable
{
    private const string UnknownDish = "00000000-0000-0000-0000-000000000099";

    private readonly CanteenApiFactory _factory = new();
    private HttpClient _manager = null!;
    private HttpClient _student = null!;
    private Guid _soup;

    public async Task InitializeAsync()
    {
        _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);
        _student = await _factory.CreateStudentAsync();
        _soup = (await _manager.CreateMenuItemAsync("Ciorbă", 12.5m)).Id;
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Given_ADish_When_Starring_Then_Returns204AndTheListHoldsIt()
    {
        var response = await _student.PutAsync($"{ApiClientExtensions.MyFavourites}/{_soup}", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var mine = await _student.GetFromJsonAsync<GetMyFavouritesResponse>(ApiClientExtensions.MyFavourites);
        mine!.Items.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            MenuItemId = _soup,
            Name = "Ciorbă",
            Price = 12.5m,
            IsActive = true,
            StarredAtUtc = _factory.Clock.GetUtcNow().UtcDateTime,
        });
        var student = await _student.AccountIdAsync();
        (await _factory.InDatabaseAsync(db => db.FavouriteDishes.AsNoTracking().CountAsync(f => f.StudentId == student && f.MenuItemId == _soup)))
            .Should().Be(1);
    }

    [Fact]
    public async Task Given_AStarredDish_When_StarringAgain_Then_Returns204AndKeepsOneStar()
    {
        await _student.PutAsync($"{ApiClientExtensions.MyFavourites}/{_soup}", null);

        var response = await _student.PutAsync($"{ApiClientExtensions.MyFavourites}/{_soup}", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _factory.InDatabaseAsync(db => db.FavouriteDishes.CountAsync())).Should().Be(1);
    }

    [Fact]
    public async Task Given_AnUnknownDish_When_Starring_Then_Returns404AndStoresNothing()
    {
        var response = await _student.PutAsync($"{ApiClientExtensions.MyFavourites}/{UnknownDish}", null);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadProblemCodeAsync()).Should().Be("MenuItem.NotFound");
        (await _factory.InDatabaseAsync(db => db.FavouriteDishes.CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_TheEmptyId_When_Starring_Then_Returns400AndStoresNothing()
    {
        var response = await _student.PutAsync($"{ApiClientExtensions.MyFavourites}/{Guid.Empty}", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Favourite.MenuItemRequired");
        (await _factory.InDatabaseAsync(db => db.FavouriteDishes.CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_AStarredDish_When_Unstarring_Then_Returns204AndRemovesIt()
    {
        await _student.PutAsync($"{ApiClientExtensions.MyFavourites}/{_soup}", null);

        var response = await _student.DeleteAsync($"{ApiClientExtensions.MyFavourites}/{_soup}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _student.GetFromJsonAsync<GetMyFavouritesResponse>(ApiClientExtensions.MyFavourites))!.Items.Should().BeEmpty();
        (await _factory.InDatabaseAsync(db => db.FavouriteDishes.CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_ADishNotStarred_When_Unstarring_Then_Returns204()
    {
        var response = await _student.DeleteAsync($"{ApiClientExtensions.MyFavourites}/{UnknownDish}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _factory.InDatabaseAsync(db => db.FavouriteDishes.CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_TheEmptyId_When_Unstarring_Then_Returns400()
    {
        var response = await _student.DeleteAsync($"{ApiClientExtensions.MyFavourites}/{Guid.Empty}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Favourite.MenuItemRequired");
        (await _factory.InDatabaseAsync(db => db.FavouriteDishes.CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_AnotherStudentsStar_When_Reading_Then_ItIsNotInTheList()
    {
        var other = await _factory.CreateStudentAsync();
        await other.PutAsync($"{ApiClientExtensions.MyFavourites}/{_soup}", null);

        var mine = await _student.GetFromJsonAsync<GetMyFavouritesResponse>(ApiClientExtensions.MyFavourites);

        mine!.Items.Should().BeEmpty();
        (await _factory.InDatabaseAsync(db => db.FavouriteDishes.CountAsync())).Should().Be(1);
    }

    [Fact]
    public async Task Given_AStarredDishDeactivated_When_Reading_Then_ItStaysStarredAndSaysSo()
    {
        await _student.PutAsync($"{ApiClientExtensions.MyFavourites}/{_soup}", null);
        await _manager.PutAsJsonAsync($"{ApiClientExtensions.MenuItems}/{_soup}", new UpdateMenuItemRequest("Ciorbă", "Soup", 12.5m, false));

        var mine = await _student.GetFromJsonAsync<GetMyFavouritesResponse>(ApiClientExtensions.MyFavourites);

        mine!.Items.Should().ContainSingle().Which.IsActive.Should().BeFalse();
        (await _factory.InDatabaseAsync(db => db.FavouriteDishes.CountAsync())).Should().Be(1);
    }

    [Fact]
    public async Task Given_AStarredDish_When_TheManagerDeletesIt_Then_ItsStarsGoWithIt()
    {
        await _student.PutAsync($"{ApiClientExtensions.MyFavourites}/{_soup}", null);

        var response = await _manager.DeleteAsync($"{ApiClientExtensions.MenuItems}/{_soup}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _student.GetFromJsonAsync<GetMyFavouritesResponse>(ApiClientExtensions.MyFavourites))!.Items.Should().BeEmpty();
        (await _factory.InDatabaseAsync(db => db.FavouriteDishes.CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_AStar_When_Reading_Then_TheJsonHasItsNamesInOrder()
    {
        await _student.PutAsync($"{ApiClientExtensions.MyFavourites}/{_soup}", null);

        var json = JsonElement.Parse(await _student.GetStringAsync(ApiClientExtensions.MyFavourites));

        json.EnumerateObject().Select(property => property.Name).Should().Equal("items");
        var item = json.GetProperty("items")[0];
        item.EnumerateObject().Select(property => property.Name).Should().Equal("menuItemId", "name", "category", "price", "isActive", "starredAtUtc");
        item.GetProperty("price").GetDecimal().Should().Be(12.5m);
        (await _factory.InDatabaseAsync(db => db.FavouriteDishes.CountAsync())).Should().Be(1);
    }

    public void Dispose() => _factory.Dispose();
}
