using CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;
using CampusCanteen.Api.Features.DailyMenus.Shared;
using CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;
using CampusCanteen.Api.Features.Orders.PlaceOrder;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.IntegrationTests.Features.Orders.PlaceOrder;

public sealed class PlaceOrderEndpointTests : IDisposable
{
    private static readonly DateOnly Today = new(2026, 11, 2);

    private readonly CanteenApiFactory _factory = new();
    private readonly HttpClient _client;

    public PlaceOrderEndpointTests() => _client = _factory.CreateClient();

    [Fact]
    [Trait("Rule", "R4")]
    public async Task Given_PublishedMenu_When_PlacingOrder_Then_Returns201AndReservesStock()
    {
        var dish = await _client.CreateMenuItemAsync("Soup");
        await _client.PublishMenuAsync(Today, dish.Id);
        var studentId = Guid.CreateVersion7();

        var response = await _client.PostAsJsonAsync(ApiClientExtensions.Orders, ApiClientExtensions.OrderRequest(studentId, Today, dish.Id));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location.Should().BeNull();
        var body = await response.Content.ReadFromJsonAsync<PlaceOrderResponse>();
        body!.StudentId.Should().Be(studentId);
        body.Lines.Should().Equal(new PlaceOrderLineResponse(dish.Id, 1));
        var stored = await _factory.InDatabaseAsync(db => db.Orders.AsNoTracking().Include(order => order.Lines).SingleAsync());
        stored.Id.Should().Be(body.Id);
        stored.Status.Should().Be(OrderStatus.Placed);
        stored.Lines.Should().ContainSingle(line => line.MenuItemId == dish.Id && line.Quantity == 1);
        (await _factory.InDatabaseAsync(db => db.Set<DailyMenuEntry>().Select(entry => entry.PortionsLeft).SingleAsync())).Should().Be(9);
        (await _factory.InDatabaseAsync(db => db.Set<PickupSlot>().Select(slot => slot.Booked).SingleAsync())).Should().Be(1);
    }

    [Fact]
    public async Task Given_NoLines_When_PlacingOrder_Then_Returns400EvenWithoutAMenu()
    {
        var request = new PlaceOrderRequest(Guid.CreateVersion7(), Today, new TimeOnly(12, 0), []);

        var response = await _client.PostAsJsonAsync(ApiClientExtensions.Orders, request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Order.EmptyLines");
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R1")]
    public async Task Given_CutoffPassed_When_PlacingOrder_Then_Returns422AndStoresNothing()
    {
        var dish = await _client.CreateMenuItemAsync("Soup");
        await _client.PublishMenuAsync(Today, dish.Id);
        _factory.Clock.Advance(TimeSpan.FromMinutes(30));

        var response = await _client.PostAsJsonAsync(ApiClientExtensions.Orders, ApiClientExtensions.OrderRequest(Guid.CreateVersion7(), Today, dish.Id));

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("Order.OrdersClosed");
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R11")]
    public async Task Given_ActiveOrderForTheDate_When_TheStudentOrdersAgain_Then_Returns409AndKeepsOneOrder()
    {
        var dish = await _client.CreateMenuItemAsync("Soup");
        await _client.PublishMenuAsync(Today, dish.Id);
        var studentId = Guid.CreateVersion7();
        await _client.PlaceOrderAsync(studentId, Today, dish.Id);

        var response = await _client.PostAsJsonAsync(ApiClientExtensions.Orders, ApiClientExtensions.OrderRequest(studentId, Today, dish.Id));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ReadProblemCodeAsync()).Should().Be("Order.AlreadyExists");
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(1);
        (await _factory.InDatabaseAsync(db => db.Set<DailyMenuEntry>().Select(entry => entry.PortionsLeft).SingleAsync())).Should().Be(9);
    }

    [Fact]
    [Trait("Rule", "R11")]
    public async Task Given_CancelledOrderForTheDate_When_TheStudentOrdersAgain_Then_Returns201()
    {
        var dish = await _client.CreateMenuItemAsync("Soup");
        await _client.PublishMenuAsync(Today, dish.Id);
        var studentId = Guid.CreateVersion7();
        var first = await _client.PlaceOrderAsync(studentId, Today, dish.Id);
        await _client.CancelOrderAsync(first.Id);

        var response = await _client.PostAsJsonAsync(ApiClientExtensions.Orders, ApiClientExtensions.OrderRequest(studentId, Today, dish.Id));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<PlaceOrderResponse>();
        body!.Id.Should().NotBe(first.Id);
        (await _factory.InDatabaseAsync(db => db.Orders.SingleAsync(order => order.Id == first.Id))).Status.Should().Be(OrderStatus.Cancelled);
        (await _factory.InDatabaseAsync(db => db.Orders.SingleAsync(order => order.Id == body.Id))).Status.Should().Be(OrderStatus.Placed);
    }

    [Fact]
    [Trait("Rule", "R11")]
    public async Task Given_ActiveOrderForTheDate_When_SavingASecondOneDirectly_Then_TheUniqueIndexRefusesIt()
    {
        var dish = await _client.CreateMenuItemAsync("Soup");
        await _client.PublishMenuAsync(Today, dish.Id);
        var studentId = Guid.CreateVersion7();
        await _client.PlaceOrderAsync(studentId, Today, dish.Id);
        var noon = PickupWindow.Create(new TimeOnly(12, 0), new TimeOnly(12, 15)).Value;
        var second = Order.Place(studentId, Today, noon, _factory.Clock.GetUtcNow().UtcDateTime, [new NewOrderLine(dish.Id, 1)]).Value;

        var save = () => _factory.InDatabaseAsync(db =>
        {
            db.Orders.Add(second);
            return db.SaveChangesAsync();
        });

        await save.Should().ThrowAsync<DbUpdateException>();
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R4")]
    public async Task Given_InactiveDish_When_PlacingOrder_Then_Returns422AndStoresNothing()
    {
        var soup = await _client.CreateMenuItemAsync("Soup");
        var oldSoup = await _client.CreateMenuItemAsync("Old soup");
        await _client.PublishMenuAsync(Today, soup.Id);
        await _client.PutAsJsonAsync($"{ApiClientExtensions.MenuItems}/{oldSoup.Id}", new UpdateMenuItemRequest("Old soup", "Soup", 10m, false));

        var response = await _client.PostAsJsonAsync(ApiClientExtensions.Orders, ApiClientExtensions.OrderRequest(Guid.CreateVersion7(), Today, oldSoup.Id));

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("MenuItem.Inactive");
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R4")]
    public async Task Given_DishNotOnTheMenu_When_PlacingOrder_Then_Returns422AndStoresNothing()
    {
        var soup = await _client.CreateMenuItemAsync("Soup");
        var pasta = await _client.CreateMenuItemAsync("Pasta");
        await _client.PublishMenuAsync(Today, soup.Id);

        var response = await _client.PostAsJsonAsync(ApiClientExtensions.Orders, ApiClientExtensions.OrderRequest(Guid.CreateVersion7(), Today, pasta.Id));

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("DailyMenu.ItemNotOnMenu");
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R4")]
    public async Task Given_InsufficientStock_When_PlacingOrder_Then_Returns409AndKeepsStock()
    {
        var dish = await _client.CreateMenuItemAsync("Soup");
        await _client.PublishMenuAsync(Today, dish.Id);
        var request = new PlaceOrderRequest(Guid.CreateVersion7(), Today, new TimeOnly(12, 0), [new PlaceOrderLineRequest(dish.Id, 11)]);

        var response = await _client.PostAsJsonAsync(ApiClientExtensions.Orders, request);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ReadProblemCodeAsync()).Should().Be("DailyMenu.SoldOut");
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(0);
        (await _factory.InDatabaseAsync(db => db.Set<DailyMenuEntry>().Select(entry => entry.PortionsLeft).SingleAsync())).Should().Be(10);
    }

    [Fact]
    [Trait("Rule", "R3")]
    public async Task Given_SlotNotOnTheMenu_When_PlacingOrder_Then_Returns422AndStoresNothing()
    {
        var dish = await _client.CreateMenuItemAsync("Soup");
        await _client.PublishMenuAsync(Today, dish.Id);
        var request = new PlaceOrderRequest(Guid.CreateVersion7(), Today, new TimeOnly(13, 0), [new PlaceOrderLineRequest(dish.Id, 1)]);

        var response = await _client.PostAsJsonAsync(ApiClientExtensions.Orders, request);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("PickupSlot.NotFound");
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(0);
        (await _factory.InDatabaseAsync(db => db.Set<DailyMenuEntry>().Select(entry => entry.PortionsLeft).SingleAsync())).Should().Be(10);
    }

    [Fact]
    [Trait("Rule", "R3")]
    public async Task Given_FullSlot_When_PlacingOrder_Then_Returns409AndKeepsOneBooking()
    {
        var dish = await _client.CreateMenuItemAsync("Soup");
        var publish = await _client.PostAsJsonAsync(
            ApiClientExtensions.DailyMenus,
            new PublishDailyMenuRequest(Today, [new MenuEntryRequest(dish.Id, 10)], [ApiClientExtensions.Noon(capacity: 1)]));
        publish.EnsureSuccessStatusCode();
        await _client.PlaceOrderAsync(Guid.CreateVersion7(), Today, dish.Id);

        var response = await _client.PostAsJsonAsync(ApiClientExtensions.Orders, ApiClientExtensions.OrderRequest(Guid.CreateVersion7(), Today, dish.Id));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ReadProblemCodeAsync()).Should().Be("PickupSlot.Full");
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(1);
        (await _factory.InDatabaseAsync(db => db.Set<PickupSlot>().Select(slot => slot.Booked).SingleAsync())).Should().Be(1);
        (await _factory.InDatabaseAsync(db => db.Set<DailyMenuEntry>().Select(entry => entry.PortionsLeft).SingleAsync())).Should().Be(9);
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }
}
