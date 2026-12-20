using System.Text.Json;

namespace CampusCanteen.Api.IntegrationTests.Features.Accounts.GetMyData;

/// <summary>D68: a student downloads everything stored about them, as one JSON file, never a password hash.</summary>
public sealed class GetMyDataEndpointTests : IDisposable
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    private readonly CanteenApiFactory _factory = new();

    [Fact]
    [Trait("Decision", "D68")]
    public async Task Given_AStudentWithAnOrderAWalletAndACart_When_Downloading_Then_TheFileHoldsThemAndNoHash()
    {
        var manager = await _factory.CreateClientAsAsync(AccountRole.Manager);
        var soup = await manager.CreateMenuItemAsync("Soup", 12.5m);
        await manager.PublishMenuAsync(Monday, soup.Id);
        await manager.PublishMenuAsync(Monday.AddDays(1), soup.Id);
        var student = await _factory.CreateStudentAsync();
        var id = await student.AccountIdAsync();
        await _factory.FundWalletAsync(id, 50m);
        var order = await student.PlaceOrderAsync(Monday, soup.Id, "Wallet");
        (await student.SaveCartAsync(Monday.AddDays(1), new TimeOnly(12, 0), (soup.Id, 2))).EnsureSuccessStatusCode();

        var response = await student.GetAsync(ApiClientExtensions.MyData);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/json");
        response.Content.Headers.ContentDisposition!.DispositionType.Should().Be("attachment");
        response.Content.Headers.ContentDisposition.FileName.Should().Be("campuscanteen-my-data-2026-11-02.json");
        var text = await response.Content.ReadAsStringAsync();
        var json = JsonElement.Parse(text);
        json.GetProperty("account").GetProperty("id").GetGuid().Should().Be(id);
        json.GetProperty("orders")[0].GetProperty("id").GetGuid().Should().Be(order.Id);
        json.GetProperty("orders")[0].GetProperty("total").GetDecimal().Should().Be(12.5m);
        json.GetProperty("orders")[0].GetProperty("lines")[0].GetProperty("menuItemName").GetString().Should().Be("Soup");
        json.GetProperty("carts")[0].GetProperty("lines")[0].GetProperty("quantity").GetInt32().Should().Be(2);
        json.GetProperty("wallet").GetProperty("balance").GetDecimal().Should().Be(37.5m);
        json.GetProperty("wallet").GetProperty("entries").GetArrayLength().Should().Be(2);
        var stored = await _factory.InDatabaseAsync(db => db.Accounts.AsNoTracking().SingleAsync(a => a.Id == id));
        text.Should().NotContain(stored.PasswordHash).And.NotContain(stored.SecurityStamp).And.NotContainEquivalentOf("password");
    }

    [Fact]
    [Trait("Decision", "D68")]
    public async Task Given_AnotherStudentsData_When_Downloading_Then_TheFileHoldsOnlyTheirOwn()
    {
        var manager = await _factory.CreateClientAsAsync(AccountRole.Manager);
        var soup = await manager.CreateMenuItemAsync("Soup");
        await manager.PublishMenuAsync(Monday, soup.Id);
        var other = await _factory.CreateStudentAsync();
        await other.PlaceOrderAsync(Monday, soup.Id);
        var student = await _factory.CreateStudentAsync();

        var json = JsonElement.Parse(await student.GetStringAsync(ApiClientExtensions.MyData));

        json.GetProperty("orders").GetArrayLength().Should().Be(0);
        json.GetProperty("carts").GetArrayLength().Should().Be(0);
        json.GetProperty("wallet").GetProperty("balance").GetDecimal().Should().Be(0m);
    }

    [Fact]
    [Trait("Rule", "R43")]
    public async Task Given_AStarredDish_When_Downloading_Then_TheFileHoldsTheStarOnly()
    {
        var manager = await _factory.CreateClientAsAsync(AccountRole.Manager);
        var soup = await manager.CreateMenuItemAsync("Soup");
        var student = await _factory.CreateStudentAsync();
        await student.PutAsync($"{ApiClientExtensions.MyFavourites}/{soup.Id}", null);
        var other = await _factory.CreateStudentAsync();
        await other.PutAsync($"{ApiClientExtensions.MyFavourites}/{soup.Id}", null);

        var json = JsonElement.Parse(await student.GetStringAsync(ApiClientExtensions.MyData));

        var favourites = json.GetProperty("favourites");
        favourites.GetArrayLength().Should().Be(1);
        favourites[0].GetProperty("menuItemId").GetGuid().Should().Be(soup.Id);
        (await _factory.InDatabaseAsync(db => db.FavouriteDishes.CountAsync())).Should().Be(2);
    }

    public void Dispose() => _factory.Dispose();
}
