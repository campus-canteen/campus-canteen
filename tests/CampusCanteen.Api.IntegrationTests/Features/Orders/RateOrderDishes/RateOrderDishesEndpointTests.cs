using CampusCanteen.Api.Features.Orders.PlaceOrder;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.IntegrationTests.Features.Orders.RateOrderDishes;

public sealed class RateOrderDishesEndpointTests : IAsyncLifetime, IDisposable
{
    private static readonly DateOnly Today = new(2026, 11, 2);
    private readonly CanteenApiFactory _factory = new();
    private HttpClient _manager = null!;
    private HttpClient _student = null!;
    private HttpClient _counter = null!;

    [Fact]
    [Trait("Rule", "R31")]
    public async Task Given_OwnPickedUpOrder_When_RatingBothDishes_Then_Returns204StoresOneRowEachAndLeavesTheOrderAsItWas()
    {
        var (orderId, soup, pasta) = await PickedUpOrderOfTwoDishesAsync();

        var response = await _student.RateAsync(orderId, (soup, true), (pasta, false));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var ratings = await _factory.InDatabaseAsync(db => db.DishRatings.AsNoTracking().ToListAsync());
        ratings.Select(rating => (rating.OrderId, rating.MenuItemId, rating.Liked)).Should().BeEquivalentTo([(orderId, soup, true), (orderId, pasta, false)]);
        var studentId = await _student.AccountIdAsync();
        ratings.Should().OnlyContain(rating => rating.StudentId == studentId);
        ratings.Should().OnlyContain(rating => rating.RatedAtUtc == _factory.Clock.GetUtcNow().UtcDateTime);
        (await _factory.InDatabaseAsync(db => db.Orders.AsNoTracking().SingleAsync(o => o.Id == orderId))).Status.Should().Be(OrderStatus.PickedUp);
    }

    [Fact]
    [Trait("Rule", "R31")]
    public async Task Given_ADishRatedBefore_When_RatingItAgain_Then_Returns204AndReplacesTheRating()
    {
        var (orderId, soup, _) = await PickedUpOrderOfTwoDishesAsync();
        await _student.RateAsync(orderId, (soup, true));

        var response = await _student.RateAsync(orderId, (soup, false));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _factory.InDatabaseAsync(db => db.DishRatings.AsNoTracking().SingleAsync())).Liked.Should().BeFalse();
    }

    [Fact]
    [Trait("Rule", "R31")]
    public async Task Given_SevenDaysAfterTheMenuDate_When_Rating_Then_Returns204()
    {
        var (orderId, soup, _) = await PickedUpOrderOfTwoDishesAsync();
        _factory.Clock.Advance(TimeSpan.FromDays(7));

        var response = await _student.RateAsync(orderId, (soup, true));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _factory.InDatabaseAsync(db => db.DishRatings.CountAsync())).Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R31")]
    public async Task Given_EightDaysAfterTheMenuDate_When_Rating_Then_Returns422RatingClosedAndStoresNothing()
    {
        var (orderId, soup, _) = await PickedUpOrderOfTwoDishesAsync();
        _factory.Clock.Advance(TimeSpan.FromDays(8));

        var response = await _student.RateAsync(orderId, (soup, true));

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("DishRating.RatingClosed");
        (await _factory.InDatabaseAsync(db => db.DishRatings.CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R31")]
    public async Task Given_APlacedOrder_When_Rating_Then_Returns409OrderNotPickedUpAndStoresNothing()
    {
        var dish = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, dish.Id);
        var orderId = (await _student.PlaceOrderAsync(Today, dish.Id)).Id;

        var response = await _student.RateAsync(orderId, (dish.Id, true));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ReadProblemCodeAsync()).Should().Be("DishRating.OrderNotPickedUp");
        (await _factory.InDatabaseAsync(db => db.DishRatings.CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R31")]
    public async Task Given_ADishNotOnTheOrder_When_Rating_Then_Returns400DishNotOnOrderAndStoresNothing()
    {
        var (orderId, soup, _) = await PickedUpOrderOfTwoDishesAsync();
        var other = await _manager.CreateMenuItemAsync("Cake");

        var response = await _student.RateAsync(orderId, (soup, true), (other.Id, true));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("DishRating.DishNotOnOrder");
        (await _factory.InDatabaseAsync(db => db.DishRatings.CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R16")]
    public async Task Given_AnotherStudentsOrder_When_Rating_Then_Returns404OrderNotFoundAndStoresNothing()
    {
        var (orderId, soup, _) = await PickedUpOrderOfTwoDishesAsync();
        var other = await _factory.CreateStudentAsync();

        var response = await other.RateAsync(orderId, (soup, true));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadProblemCodeAsync()).Should().Be("Order.NotFound");
        (await _factory.InDatabaseAsync(db => db.DishRatings.CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_AnUnknownOrder_When_Rating_Then_Returns404OrderNotFound()
    {
        var response = await _student.RateAsync(Guid.CreateVersion7(), (Guid.CreateVersion7(), true));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadProblemCodeAsync()).Should().Be("Order.NotFound");
        (await _factory.InDatabaseAsync(db => db.DishRatings.CountAsync())).Should().Be(0);
    }

    [Theory]
    [InlineData("""{"ratings":[]}""", "DishRating.EmptyRatings")]
    [InlineData("""{}""", "DishRating.EmptyRatings")]
    [InlineData("""{"ratings":[{"menuItemId":"00000000-0000-0000-0000-000000000000","liked":true}]}""", "DishRating.MenuItemRequired")]
    [InlineData("""{"ratings":[{"menuItemId":"01a10000-0000-7000-8000-000000000001"}]}""", "DishRating.LikedRequired")]
    [InlineData("""{"ratings":[{"menuItemId":"01a10000-0000-7000-8000-000000000001","liked":true},{"menuItemId":"01a10000-0000-7000-8000-000000000001","liked":false}]}""", "DishRating.DuplicateDish")]
    [InlineData("""{"ratings":[null]}""", "Request.Malformed")]
    public async Task Given_AMalformedBody_When_Rating_Then_Returns400WithItsCodeAndStoresNothing(string json, string expectedCode)
    {
        var (orderId, _, _) = await PickedUpOrderOfTwoDishesAsync();
        using var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

        var response = await _student.PutAsync(ApiClientExtensions.Ratings(orderId), content);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be(expectedCode);
        (await _factory.InDatabaseAsync(db => db.DishRatings.CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_AnOrderWithRatings_When_DeletingTheOrderRow_Then_ItsRatingsGoWithIt()
    {
        var (orderId, soup, _) = await PickedUpOrderOfTwoDishesAsync();
        await _student.RateAsync(orderId, (soup, true));

        await _factory.InDatabaseAsync(db => db.Orders.Where(o => o.Id == orderId).ExecuteDeleteAsync());

        (await _factory.InDatabaseAsync(db => db.DishRatings.CountAsync())).Should().Be(0);
    }

    public async Task InitializeAsync()
    {
        _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);
        _student = await _factory.CreateStudentAsync();
        _counter = await _factory.CreateClientAsAsync(AccountRole.CounterStaff);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose()
    {
        _factory.Dispose();
    }

    /// <summary>The student's order of one soup and one pasta today, picked up at the counter.</summary>
    private async Task<(Guid OrderId, Guid Soup, Guid Pasta)> PickedUpOrderOfTwoDishesAsync()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup");
        var pasta = await _manager.CreateMenuItemAsync("Pasta");
        await _manager.PublishMenuAsync(Today, soup.Id, pasta.Id);
        var placed = await _student.PostAsJsonAsync(ApiClientExtensions.Orders, new PlaceOrderRequest(
            Today, new TimeOnly(12, 0), [new PlaceOrderLineRequest(soup.Id, 1), new PlaceOrderLineRequest(pasta.Id, 1)]));
        var orderId = (await placed.Content.ReadFromJsonAsync<PlaceOrderResponse>())!.Id;
        await _counter.MarkPickedUpAsync(orderId);
        return (orderId, soup.Id, pasta.Id);
    }
}
