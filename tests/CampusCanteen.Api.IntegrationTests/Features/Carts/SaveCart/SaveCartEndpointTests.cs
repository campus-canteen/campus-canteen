using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Carts;
using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.IntegrationTests.Features.Carts.SaveCart;

public sealed class SaveCartEndpointTests : IAsyncLifetime, IDisposable
{
    private static readonly DateOnly Today = new(2026, 11, 2);
    private static readonly DateOnly Tomorrow = Today.AddDays(1);
    private static readonly TimeOnly Noon = new(12, 0);

    private readonly CanteenApiFactory _factory = new();
    private HttpClient _manager = null!;
    private HttpClient _student = null!;

    [Fact]
    [Trait("Rule", "R28")]
    public async Task Given_AnOpenMenu_When_SavingACart_Then_Returns204AndStoresItWithoutReservingAnything()
    {
        var dish = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, dish.Id);
        var studentId = await _student.AccountIdAsync();

        var response = await _student.SaveCartAsync(Today, Noon, (dish.Id, 2));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var cart = await StoredCartAsync();
        cart.StudentId.Should().Be(studentId);
        cart.MenuDate.Should().Be(Today);
        cart.PickupStart.Should().Be(Noon);
        cart.Lines.Should().Equal(new CartLine(dish.Id, 2));
        cart.UpdatedAtUtc.Should().Be(_factory.Clock.GetUtcNow().UtcDateTime);
        (await _factory.InDatabaseAsync(db => db.Set<DailyMenuEntry>().Select(e => e.PortionsLeft).SingleAsync())).Should().Be(10);
        (await _factory.InDatabaseAsync(db => db.Set<PickupSlot>().Select(s => s.Booked).SingleAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R28")]
    public async Task Given_ASavedCart_When_SavingAgain_Then_TheLastSaveWinsInTheSameRow()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup");
        var pasta = await _manager.CreateMenuItemAsync("Pasta");
        await _manager.PublishMenuAsync(Today, soup.Id, pasta.Id);
        (await _student.SaveCartAsync(Today, Noon, (soup.Id, 2))).EnsureSuccessStatusCode();
        var first = await StoredCartAsync();

        var response = await _student.SaveCartAsync(Today, null, (pasta.Id, 1), (soup.Id, 2));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var cart = await StoredCartAsync();
        cart.Id.Should().Be(first.Id);
        cart.PickupStart.Should().BeNull();
        cart.Lines.Should().BeEquivalentTo([new CartLine(pasta.Id, 1), new CartLine(soup.Id, 2)]);
    }

    [Fact]
    [Trait("Rule", "R28")]
    public async Task Given_ASavedCart_When_SavingAnEmptyOne_Then_Returns204AndDeletesIt()
    {
        var dish = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, dish.Id);
        (await _student.SaveCartAsync(Today, Noon, (dish.Id, 2))).EnsureSuccessStatusCode();

        var response = await _student.SaveCartAsync(Today, null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _factory.InDatabaseAsync(db => db.Carts.CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R28")]
    public async Task Given_ACartForTodayAndTomorrow_When_SavingTomorrowsTheNextDay_Then_TodaysCartIsRemoved()
    {
        var dish = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, dish.Id);
        await _manager.PublishMenuAsync(Tomorrow, dish.Id);
        (await _student.SaveCartAsync(Today, Noon, (dish.Id, 1))).EnsureSuccessStatusCode();
        _factory.Clock.Advance(TimeSpan.FromDays(1) - TimeSpan.FromHours(2));

        var response = await _student.SaveCartAsync(Tomorrow, Noon, (dish.Id, 2));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var cart = await StoredCartAsync();
        cart.MenuDate.Should().Be(Tomorrow);
    }

    [Fact]
    public async Task Given_ADishTwice_When_SavingACart_Then_Returns400DuplicateLineEvenWithoutAMenu()
    {
        var dishId = Guid.CreateVersion7();

        var response = await _student.SaveCartAsync(Tomorrow, null, (dishId, 1), (dishId, 2));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Cart.DuplicateLine");
        (await _factory.InDatabaseAsync(db => db.Carts.CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_ANullLine_When_SavingACart_Then_Returns400Malformed()
    {
        var body = new { date = Tomorrow, pickupStart = (TimeOnly?)null, lines = new object?[] { null } };

        var response = await _student.PutAsJsonAsync(ApiClientExtensions.Cart, body);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Request.Malformed");
        (await _factory.InDatabaseAsync(db => db.Carts.CountAsync())).Should().Be(0);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public async Task Given_AQuantityBelowOne_When_SavingACart_Then_Returns400InvalidQuantity(int quantity)
    {
        var response = await _student.SaveCartAsync(Tomorrow, null, (Guid.CreateVersion7(), quantity));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Cart.InvalidQuantity");
        (await _factory.InDatabaseAsync(db => db.Carts.CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R1")]
    public async Task Given_TheCutoffPassed_When_SavingACart_Then_Returns422OrdersClosed()
    {
        var dish = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, dish.Id);
        _factory.Clock.Advance(TimeSpan.FromMinutes(30));

        var response = await _student.SaveCartAsync(Today, Noon, (dish.Id, 1));

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("Order.OrdersClosed");
        (await _factory.InDatabaseAsync(db => db.Carts.CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R28")]
    public async Task Given_NoMenuForTheDay_When_SavingACart_Then_Returns404DailyMenuNotFound()
    {
        var dish = await _manager.CreateMenuItemAsync("Soup");

        var response = await _student.SaveCartAsync(Tomorrow, null, (dish.Id, 1));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadProblemCodeAsync()).Should().Be("DailyMenu.NotFound");
        (await _factory.InDatabaseAsync(db => db.Carts.CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R28")]
    public async Task Given_ADishNotOnTheMenu_When_SavingACart_Then_Returns422ItemNotOnMenu()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup");
        var pasta = await _manager.CreateMenuItemAsync("Pasta");
        await _manager.PublishMenuAsync(Today, soup.Id);

        var response = await _student.SaveCartAsync(Today, null, (soup.Id, 1), (pasta.Id, 1));

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("DailyMenu.ItemNotOnMenu");
        (await _factory.InDatabaseAsync(db => db.Carts.CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R28")]
    public async Task Given_AWindowNotOnTheMenu_When_SavingACart_Then_Returns422SlotNotFound()
    {
        var dish = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, dish.Id);

        var response = await _student.SaveCartAsync(Today, new TimeOnly(13, 0), (dish.Id, 1));

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("PickupSlot.NotFound");
        (await _factory.InDatabaseAsync(db => db.Carts.CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_TwoStudents_When_EachSavesTheDaysCart_Then_EachKeepsTheirOwn()
    {
        var dish = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, dish.Id);
        var other = await _factory.CreateStudentAsync();
        (await other.SaveCartAsync(Today, Noon, (dish.Id, 1))).EnsureSuccessStatusCode();

        var response = await _student.SaveCartAsync(Today, null, (dish.Id, 2));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var quantities = await _factory.InDatabaseAsync(db => db.Carts.AsNoTracking().ToListAsync());
        quantities.Select(cart => cart.Lines.Single().Quantity).Should().BeEquivalentTo([1, 2]);
    }

    [Fact]
    [Trait("Rule", "R29")]
    public async Task Given_MoreThanTheShareOfADish_When_SavingACart_Then_Returns422TooManyPortionsAndStoresNothing()
    {
        var dish = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, dish.Id);

        var response = await _student.SaveCartAsync(Today, Noon, (dish.Id, 3));

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("Order.TooManyPortions");
        (await _factory.InDatabaseAsync(db => db.Carts.CountAsync())).Should().Be(0);
    }

    public async Task InitializeAsync()
    {
        _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);
        _student = await _factory.CreateStudentAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose() => _factory.Dispose();

    private Task<Cart> StoredCartAsync() => _factory.InDatabaseAsync(db => db.Carts.AsNoTracking().SingleAsync());
}
