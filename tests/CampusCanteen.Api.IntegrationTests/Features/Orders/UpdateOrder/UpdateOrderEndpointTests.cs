using CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;
using CampusCanteen.Api.Features.DailyMenus.Shared;
using CampusCanteen.Api.Features.Orders.PlaceOrder;
using CampusCanteen.Api.Features.Orders.UpdateOrder;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.IntegrationTests.Features.Orders.UpdateOrder;

public sealed class UpdateOrderEndpointTests : IAsyncLifetime, IDisposable
{
    private static readonly DateOnly Today = new(2026, 11, 2);
    private static readonly TimeOnly Noon = new(12, 0);
    private static readonly TimeOnly Quarter = new(12, 15);

    private readonly CanteenApiFactory _factory = new();
    private HttpClient _manager = null!;
    private HttpClient _student = null!;

    [Fact]
    [Trait("Rule", "R20")]
    public async Task Given_PlacedOrder_When_ChangingQuantityAndWindow_Then_Returns200AndMovesStockAndBooking()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup");
        await PublishWithTwoWindowsAsync(laterCapacity: 5, soup.Id);
        var order = await _student.PlaceOrderAsync(Today, soup.Id);

        var response = await _student.UpdateOrderAsync(order.Id, Quarter, (soup.Id, 2));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<UpdateOrderResponse>();
        body!.Id.Should().Be(order.Id);
        body.PickupStart.Should().Be(Quarter);
        body.Lines.Should().BeEquivalentTo([new UpdateOrderLineResponse(soup.Id, 2, 10m)]);
        var stored = await StoredOrderAsync(order.Id);
        stored.Pickup.Start.Should().Be(Quarter);
        stored.Lines.Should().ContainSingle(line => line.MenuItemId == soup.Id && line.Quantity == 2);
        (await PortionsLeftAsync(soup.Id)).Should().Be(8);
        (await BookedAsync(Noon)).Should().Be(0);
        (await BookedAsync(Quarter)).Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R20")]
    public async Task Given_PlacedOrder_When_SwappingTheDish_Then_DeletesTheOldLineAndReleasesItsPortions()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup");
        var pasta = await _manager.CreateMenuItemAsync("Pasta");
        await _manager.PublishMenuAsync(Today, soup.Id, pasta.Id);
        var order = await _student.PlaceOrderAsync(Today, soup.Id);

        var response = await _student.UpdateOrderAsync(order.Id, Noon, (pasta.Id, 2));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<UpdateOrderResponse>())!.Lines.Should().BeEquivalentTo([new UpdateOrderLineResponse(pasta.Id, 2, 10m)]);
        (await _factory.InDatabaseAsync(db => db.Set<OrderLine>().AsNoTracking().ToListAsync()))
            .Should().ContainSingle(line => line.MenuItemId == pasta.Id && line.Quantity == 2);
        (await PortionsLeftAsync(soup.Id)).Should().Be(10);
        (await PortionsLeftAsync(pasta.Id)).Should().Be(8);
    }

    [Fact]
    [Trait("Rule", "R20")]
    public async Task Given_OnlyTheLinesChange_When_UpdatingOrder_Then_TheOrderGetsANewVersion()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, soup.Id);
        var order = await _student.PlaceOrderAsync(Today, soup.Id);
        var before = await VersionAsync(order.Id);

        var response = await _student.UpdateOrderAsync(order.Id, Noon, (soup.Id, 2));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<UpdateOrderResponse>())!.Lines.Should().BeEquivalentTo([new UpdateOrderLineResponse(soup.Id, 2, 10m)]);
        (await VersionAsync(order.Id)).Should().NotBe(before);
    }

    [Fact]
    [Trait("Rule", "R20")]
    public async Task Given_TheSameLinesAndWindow_When_UpdatingOrder_Then_Returns200AndStoresNothing()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, soup.Id);
        var order = await _student.PlaceOrderAsync(Today, soup.Id);
        var before = await VersionAsync(order.Id);

        var response = await _student.UpdateOrderAsync(order.Id, Noon, (soup.Id, 1));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<UpdateOrderResponse>())!.Lines.Should().BeEquivalentTo([new UpdateOrderLineResponse(soup.Id, 1, 10m)]);
        (await VersionAsync(order.Id)).Should().Be(before);
        (await PortionsLeftAsync(soup.Id)).Should().Be(9);
    }

    [Fact]
    [Trait("Rule", "R20")]
    public async Task Given_CutoffPassed_When_UpdatingOrder_Then_Returns422AndKeepsTheOrder()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, soup.Id);
        var order = await _student.PlaceOrderAsync(Today, soup.Id);
        _factory.Clock.Advance(TimeSpan.FromMinutes(30));

        var response = await _student.UpdateOrderAsync(order.Id, Noon, (soup.Id, 3));

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("Order.OrdersClosed");
        (await StoredOrderAsync(order.Id)).Lines.Should().ContainSingle(line => line.Quantity == 1);
        (await PortionsLeftAsync(soup.Id)).Should().Be(9);
    }

    [Fact]
    [Trait("Rule", "R20")]
    public async Task Given_CancelledOrder_When_UpdatingOrder_Then_Returns409InvalidTransition()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, soup.Id);
        var order = await _student.PlaceOrderAsync(Today, soup.Id);
        await _student.CancelOrderAsync(order.Id);

        var response = await _student.UpdateOrderAsync(order.Id, Noon, (soup.Id, 2));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ReadProblemCodeAsync()).Should().Be("Order.InvalidTransition");
        (await StoredOrderAsync(order.Id)).Status.Should().Be(OrderStatus.Cancelled);
        (await PortionsLeftAsync(soup.Id)).Should().Be(10);
    }

    [Fact]
    [Trait("Rule", "R16")]
    public async Task Given_AnotherStudentsOrder_When_UpdatingOrder_Then_Returns404AndKeepsIt()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, soup.Id);
        var order = await (await _factory.CreateStudentAsync()).PlaceOrderAsync(Today, soup.Id);

        var response = await _student.UpdateOrderAsync(order.Id, Noon, (soup.Id, 3));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadProblemCodeAsync()).Should().Be("Order.NotFound");
        (await StoredOrderAsync(order.Id)).Lines.Should().ContainSingle(line => line.Quantity == 1);
        (await PortionsLeftAsync(soup.Id)).Should().Be(9);
    }

    [Fact]
    public async Task Given_NoLines_When_UpdatingOrder_Then_Returns400AndKeepsTheOrder()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, soup.Id);
        var order = await _student.PlaceOrderAsync(Today, soup.Id);

        var response = await _student.UpdateOrderAsync(order.Id, Noon);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Order.EmptyLines");
        (await StoredOrderAsync(order.Id)).Lines.Should().ContainSingle(line => line.Quantity == 1);
    }

    [Fact]
    [Trait("Rule", "R19")]
    public async Task Given_MoreThanIsLeft_When_UpdatingOrder_Then_Returns409AndRecordsTheExtraPortionsTurnedAway()
    {
        // R29 set aside (D61): this test is about stock, so one order may take the whole dish.
        using var factory = new CanteenApiFactory(CanteenApiFactory.WholeDishShare);
        var manager = await factory.CreateClientAsAsync(AccountRole.Manager);
        var student = await factory.CreateClientAsAsync(AccountRole.Student);
        var soup = await manager.CreateMenuItemAsync("Soup");
        await manager.PublishMenuAsync(Today, soup.Id);
        var order = await student.PlaceOrderAsync(Today, soup.Id);
        var other = await factory.CreateStudentAsync();
        (await other.PostAsJsonAsync(ApiClientExtensions.Orders, new PlaceOrderRequest(Today, Noon, [new PlaceOrderLineRequest(soup.Id, 8)]))).EnsureSuccessStatusCode();

        var response = await student.UpdateOrderAsync(order.Id, Noon, (soup.Id, 3));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ReadProblemCodeAsync()).Should().Be("DailyMenu.SoldOut");
        (await factory.InDatabaseAsync(db => db.SoldOutRefusals.AsNoTracking().ToListAsync()))
            .Should().ContainSingle(refusal => refusal.MenuItemId == soup.Id && refusal.Portions == 2);
        (await factory.InDatabaseAsync(db => db.Orders.AsNoTracking().Include(stored => stored.Lines).SingleAsync(stored => stored.Id == order.Id))).Lines.Should().ContainSingle(line => line.Quantity == 1);
        (await factory.InDatabaseAsync(db => db.Set<DailyMenuEntry>().AsNoTracking().Select(entry => entry.PortionsLeft).SingleAsync())).Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R3")]
    public async Task Given_AFullWindow_When_MovingTheOrderThere_Then_Returns409AndKeepsTheOldBooking()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup");
        await PublishWithTwoWindowsAsync(laterCapacity: 1, soup.Id);
        var other = await _factory.CreateStudentAsync();
        var otherOrder = await other.PlaceOrderAsync(Today, soup.Id);
        await other.UpdateOrderAsync(otherOrder.Id, Quarter, (soup.Id, 1));
        var order = await _student.PlaceOrderAsync(Today, soup.Id);

        var response = await _student.UpdateOrderAsync(order.Id, Quarter, (soup.Id, 1));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ReadProblemCodeAsync()).Should().Be("PickupSlot.Full");
        (await StoredOrderAsync(order.Id)).Pickup.Start.Should().Be(Noon);
        (await BookedAsync(Noon)).Should().Be(1);
        (await BookedAsync(Quarter)).Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R29")]
    public async Task Given_MoreThanTheShareOfADish_When_UpdatingOrder_Then_Returns422TooManyPortionsAndChangesNothing()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, soup.Id);
        var order = await _student.PlaceOrderAsync(Today, soup.Id);

        var response = await _student.UpdateOrderAsync(order.Id, Noon, (soup.Id, 3));

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("Order.TooManyPortions");
        (await StoredOrderAsync(order.Id)).Lines.Should().ContainSingle(line => line.Quantity == 1);
        (await PortionsLeftAsync(soup.Id)).Should().Be(9);
    }

    [Fact]
    public async Task Given_ANullLine_When_UpdatingOrder_Then_Returns400Malformed()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, soup.Id);
        var order = await _student.PlaceOrderAsync(Today, soup.Id);
        var body = new { pickupStart = Noon, lines = new object?[] { null } };

        var response = await _student.PutAsJsonAsync($"{ApiClientExtensions.Orders}/{order.Id}", body);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Request.Malformed");
        (await StoredOrderAsync(order.Id)).Lines.Should().ContainSingle(line => line.Quantity == 1);
    }

    public async Task InitializeAsync()
    {
        _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);
        _student = await _factory.CreateClientAsAsync(AccountRole.Student);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose()
    {
        _factory.Dispose();
    }

    private async Task PublishWithTwoWindowsAsync(int laterCapacity, Guid dishId)
    {
        var request = new PublishDailyMenuRequest(
            Today,
            [new MenuEntryRequest(dishId, 10)],
            [ApiClientExtensions.Noon(), new PickupSlotRequest(Quarter, Quarter.AddMinutes(15), laterCapacity)]);
        (await _manager.PostAsJsonAsync(ApiClientExtensions.DailyMenus, request)).EnsureSuccessStatusCode();
    }

    private Task<Order> StoredOrderAsync(Guid id) =>
        _factory.InDatabaseAsync(db => db.Orders.AsNoTracking().Include(order => order.Lines).SingleAsync(order => order.Id == id));

    private Task<Guid> VersionAsync(Guid id) =>
        _factory.InDatabaseAsync(db => db.Orders.AsNoTracking()
            .Where(order => order.Id == id)
            .Select(order => EF.Property<Guid>(order, CampusCanteenDbContext.VersionProperty))
            .SingleAsync());

    private Task<int> PortionsLeftAsync(Guid dishId) =>
        _factory.InDatabaseAsync(db => db.Set<DailyMenuEntry>().AsNoTracking()
            .Where(entry => entry.MenuItemId == dishId)
            .Select(entry => entry.PortionsLeft)
            .SingleAsync());

    private Task<int> BookedAsync(TimeOnly start) =>
        _factory.InDatabaseAsync(db => db.Set<PickupSlot>().AsNoTracking()
            .Where(slot => slot.Window.Start == start)
            .Select(slot => slot.Booked)
            .SingleAsync());
}
