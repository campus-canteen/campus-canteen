using CampusCanteen.Api.Features.MenuItems.CreateMenuItem;
using CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;
using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Api.IntegrationTests.Features.MenuItems.UpdateMenuItem;

public sealed class UpdateMenuItemEndpointTests : IAsyncLifetime, IDisposable
{
    private readonly CanteenApiFactory _factory = new();
    private HttpClient _manager = null!;

    [Fact]
    public async Task Given_ExistingDish_When_Updating_Then_Returns200AndStoresTheChange()
    {
        var soup = await _manager.CreateMenuItemAsync("Tomato soup");

        var response = await _manager.PutAsJsonAsync($"{ApiClientExtensions.MenuItems}/{soup.Id}", new UpdateMenuItemRequest("Lentil soup", "Starter", 13m, false));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<UpdateMenuItemResponse>();
        body.Should().BeEquivalentTo(new UpdateMenuItemResponse(soup.Id, "Lentil soup", "Starter", 13m, false, string.Empty, []));
        var stored = await _factory.InDatabaseAsync(db => db.MenuItems.AsNoTracking().SingleAsync());
        stored.Name.Should().Be("Lentil soup");
        stored.Price.Amount.Should().Be(13m);
        stored.IsActive.Should().BeFalse();
    }

    [Fact]
    [Trait("Rule", "R12")]
    public async Task Given_NameOfAnotherDish_When_Renaming_Then_Returns409DuplicateNameAndStoresNothing()
    {
        await _manager.CreateMenuItemAsync("Tomato soup");
        var pasta = await _manager.CreateMenuItemAsync("Pasta");

        var response = await _manager.PutAsJsonAsync($"{ApiClientExtensions.MenuItems}/{pasta.Id}", new UpdateMenuItemRequest("Tomato soup", "Soup", 99m, null));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ReadProblemCodeAsync()).Should().Be("MenuItem.DuplicateName");
        var names = await _factory.InDatabaseAsync(db => db.MenuItems.AsNoTracking().OrderBy(m => m.Name).Select(m => m.Name).ToListAsync());
        names.Should().Equal("Pasta", "Tomato soup");
    }

    [Fact]
    [Trait("Rule", "R21")]
    [Trait("Rule", "R22")]
    public async Task Given_NoDescriptionOrAllergens_When_Updating_Then_Returns200AndKeepsTheDishOwn()
    {
        var pie = await CreatePieAsync();

        var response = await _manager.PutAsJsonAsync($"{ApiClientExtensions.MenuItems}/{pie.Id}", new UpdateMenuItemRequest("Apple pie", "Dessert", 8m, null));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<UpdateMenuItemResponse>();
        body!.Description.Should().Be("Apples");
        body.Allergens.Should().Equal("Gluten", "Milk");
        var stored = await _factory.InDatabaseAsync(db => db.MenuItems.AsNoTracking().SingleAsync());
        stored.Price.Amount.Should().Be(8m);
        stored.Description.Should().Be("Apples");
        stored.Allergens.Should().Be(Allergens.Gluten | Allergens.Milk);
    }

    [Fact]
    [Trait("Rule", "R21")]
    [Trait("Rule", "R22")]
    public async Task Given_NewDescriptionAndAllergens_When_Updating_Then_Returns200AndStoresThem()
    {
        var pie = await CreatePieAsync();
        var request = new UpdateMenuItemRequest("Apple pie", "Dessert", 7m, null, " Apples and cinnamon ", ["Eggs"]);

        var response = await _manager.PutAsJsonAsync($"{ApiClientExtensions.MenuItems}/{pie.Id}", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<UpdateMenuItemResponse>();
        body!.Description.Should().Be("Apples and cinnamon");
        body.Allergens.Should().Equal("Eggs");
        var stored = await _factory.InDatabaseAsync(db => db.MenuItems.AsNoTracking().SingleAsync());
        stored.Description.Should().Be("Apples and cinnamon");
        stored.Allergens.Should().Be(Allergens.Eggs);
    }

    [Fact]
    [Trait("Rule", "R21")]
    [Trait("Rule", "R22")]
    public async Task Given_EmptyDescriptionAndAllergens_When_Updating_Then_Returns200AndClearsThem()
    {
        var pie = await CreatePieAsync();
        var request = new UpdateMenuItemRequest("Apple pie", "Dessert", 7m, null, string.Empty, []);

        var response = await _manager.PutAsJsonAsync($"{ApiClientExtensions.MenuItems}/{pie.Id}", request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<UpdateMenuItemResponse>();
        body!.Description.Should().BeEmpty();
        body.Allergens.Should().BeEmpty();
        var stored = await _factory.InDatabaseAsync(db => db.MenuItems.AsNoTracking().SingleAsync());
        stored.Description.Should().BeEmpty();
        stored.Allergens.Should().Be(Allergens.None);
    }

    [Fact]
    [Trait("Rule", "R22")]
    public async Task Given_AnAllergenNotOnTheList_When_Updating_Then_Returns400UnknownAllergenAndStoresNothing()
    {
        var pie = await CreatePieAsync();
        var request = new UpdateMenuItemRequest("Pie", "Dessert", 9m, false, null, ["Cinnamon"]);

        var response = await _manager.PutAsJsonAsync($"{ApiClientExtensions.MenuItems}/{pie.Id}", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("MenuItem.UnknownAllergen");
        var stored = await _factory.InDatabaseAsync(db => db.MenuItems.AsNoTracking().SingleAsync());
        stored.Name.Should().Be("Apple pie");
        stored.Allergens.Should().Be(Allergens.Gluten | Allergens.Milk);
    }

    [Fact]
    [Trait("Rule", "R21")]
    public async Task Given_DescriptionOf301Characters_When_Updating_Then_Returns400DescriptionTooLongAndStoresNothing()
    {
        var pie = await CreatePieAsync();
        var request = new UpdateMenuItemRequest("Pie", "Dessert", 9m, false, new string('a', 301));

        var response = await _manager.PutAsJsonAsync($"{ApiClientExtensions.MenuItems}/{pie.Id}", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("MenuItem.DescriptionTooLong");
        var stored = await _factory.InDatabaseAsync(db => db.MenuItems.AsNoTracking().SingleAsync());
        stored.Name.Should().Be("Apple pie");
        stored.Description.Should().Be("Apples");
    }

    [Fact]
    public async Task Given_UnknownId_When_Updating_Then_Returns404NotFoundAndStoresNothing()
    {
        var unknown = Guid.CreateVersion7();

        var response = await _manager.PutAsJsonAsync($"{ApiClientExtensions.MenuItems}/{unknown}", new UpdateMenuItemRequest("Soup", "Soup", 10m, null));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadProblemCodeAsync()).Should().Be("MenuItem.NotFound");
        (await _factory.InDatabaseAsync(db => db.MenuItems.CountAsync())).Should().Be(0);
    }

    private async Task<CreateMenuItemResponse> CreatePieAsync()
    {
        var response = await _manager.PostAsJsonAsync(ApiClientExtensions.MenuItems, new CreateMenuItemRequest("Apple pie", "Dessert", 7m, "Apples", ["Milk", "Gluten"]));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CreateMenuItemResponse>())!;
    }

    public async Task InitializeAsync() => _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose()
    {
        _factory.Dispose();
    }
}
