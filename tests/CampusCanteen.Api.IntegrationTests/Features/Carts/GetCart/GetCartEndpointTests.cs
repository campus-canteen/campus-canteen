using CampusCanteen.Api.Features.Carts.GetCart;
using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.IntegrationTests.Features.Carts.GetCart;

public sealed class GetCartEndpointTests : IAsyncLifetime, IDisposable
{
    private static readonly DateOnly Today = new(2026, 11, 2);
    private static readonly DateOnly Tomorrow = Today.AddDays(1);
    private static readonly TimeOnly Noon = new(12, 0);

    private readonly CanteenApiFactory _factory = new();
    private HttpClient _manager = null!;
    private HttpClient _student = null!;

    [Fact]
    [Trait("Rule", "R28")]
    public async Task Given_ASavedCart_When_GettingIt_Then_Returns200WithItsWindowAndLines()
    {
        var dish = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, dish.Id);
        (await _student.SaveCartAsync(Today, Noon, (dish.Id, 2))).EnsureSuccessStatusCode();

        var response = await _student.GetAsync(ApiClientExtensions.CartOn(Today));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetCartResponse>();
        body.Should().BeEquivalentTo(new GetCartResponse(Today, Noon, [new GetCartLineResponse(dish.Id, 2)]));
        (await _factory.InDatabaseAsync(db => db.Carts.AsNoTracking().CountAsync())).Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R28")]
    public async Task Given_ACartSaved_When_TheStudentSignsInOnAnotherDevice_Then_FindsTheSameCart()
    {
        var dish = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, dish.Id);
        await _factory.AddAccountAsync("ana@test.example", AccountRole.Student);
        var laptop = _factory.CreateClient();
        (await laptop.SignInAsync("ana@test.example", CanteenApiFactoryBase.TestPassword)).EnsureSuccessStatusCode();
        (await laptop.SaveCartAsync(Today, Noon, (dish.Id, 2))).EnsureSuccessStatusCode();
        (await laptop.PostAsync(ApiClientExtensions.SignOut, content: null)).EnsureSuccessStatusCode();
        var phone = _factory.CreateClient();
        (await phone.SignInAsync("ana@test.example", CanteenApiFactoryBase.TestPassword)).EnsureSuccessStatusCode();

        var response = await phone.GetAsync(ApiClientExtensions.CartOn(Today));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<GetCartResponse>())!.Lines.Should().Equal(new GetCartLineResponse(dish.Id, 2));
        (await _factory.InDatabaseAsync(db => db.Carts.AsNoTracking().CountAsync())).Should().Be(1);
    }

    [Fact]
    public async Task Given_NoCart_When_GettingIt_Then_Returns200WithAnEmptyCart()
    {
        var response = await _student.GetAsync(ApiClientExtensions.CartOn(Tomorrow));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<GetCartResponse>()).Should().BeEquivalentTo(new GetCartResponse(Tomorrow, null, []));
        (await _factory.InDatabaseAsync(db => db.Carts.CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_AnotherStudentsCart_When_GettingTheDaysCart_Then_ReturnsAnEmptyCart()
    {
        var dish = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, dish.Id);
        var other = await _factory.CreateStudentAsync();
        (await other.SaveCartAsync(Today, Noon, (dish.Id, 1))).EnsureSuccessStatusCode();

        var response = await _student.GetAsync(ApiClientExtensions.CartOn(Today));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<GetCartResponse>())!.Lines.Should().BeEmpty();
        (await _factory.InDatabaseAsync(db => db.Carts.AsNoTracking().CountAsync())).Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R1")]
    public async Task Given_ACartAndTheCutoffPassed_When_GettingIt_Then_ReturnsAnEmptyCartAndKeepsTheRow()
    {
        var dish = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, dish.Id);
        (await _student.SaveCartAsync(Today, Noon, (dish.Id, 2))).EnsureSuccessStatusCode();
        _factory.Clock.Advance(TimeSpan.FromMinutes(30));

        var response = await _student.GetAsync(ApiClientExtensions.CartOn(Today));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<GetCartResponse>()).Should().BeEquivalentTo(new GetCartResponse(Today, null, []));
        (await _factory.InDatabaseAsync(db => db.Carts.AsNoTracking().CountAsync())).Should().Be(1);
    }

    [Fact]
    public async Task Given_NoDate_When_GettingTheCart_Then_Returns400MenuDateRequired()
    {
        var response = await _student.GetAsync(ApiClientExtensions.Cart);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Cart.MenuDateRequired");
        (await _factory.InDatabaseAsync(db => db.Carts.CountAsync())).Should().Be(0);
    }

    public async Task InitializeAsync()
    {
        _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);
        _student = await _factory.CreateStudentAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose() => _factory.Dispose();
}
