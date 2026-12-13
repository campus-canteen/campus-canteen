using CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;
using CampusCanteen.Api.Features.DailyMenus.Shared;
using CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;
using CampusCanteen.Api.Features.Orders.PlaceOrder;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.IntegrationTests.Features.Orders.PlaceOrder;

public sealed class PlaceOrderEndpointTests : IAsyncLifetime, IDisposable
{
    private static readonly DateOnly Today = new(2026, 11, 2);

    private readonly CanteenApiFactory _factory = new();
    private HttpClient _manager = null!;
    private HttpClient _student = null!;

    [Fact]
    [Trait("Rule", "R4")]
    public async Task Given_PublishedMenu_When_PlacingOrder_Then_Returns201AndReservesStock()
    {
        var dish = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, dish.Id);
        var studentId = await _student.AccountIdAsync();

        var response = await _student.PostAsJsonAsync(ApiClientExtensions.Orders, ApiClientExtensions.OrderRequest(Today, dish.Id));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location.Should().BeNull();
        var body = await response.Content.ReadFromJsonAsync<PlaceOrderResponse>();
        body!.StudentId.Should().Be(studentId);
        body.Lines.Should().Equal(new PlaceOrderLineResponse(dish.Id, 1, 10m));
        var stored = await _factory.InDatabaseAsync(db => db.Orders.AsNoTracking().Include(order => order.Lines).SingleAsync());
        stored.Id.Should().Be(body.Id);
        stored.Status.Should().Be(OrderStatus.Placed);
        stored.Lines.Should().ContainSingle(line => line.MenuItemId == dish.Id && line.Quantity == 1);
        (await _factory.InDatabaseAsync(db => db.Set<DailyMenuEntry>().Select(entry => entry.PortionsLeft).SingleAsync())).Should().Be(9);
        (await _factory.InDatabaseAsync(db => db.Set<PickupSlot>().Select(slot => slot.Booked).SingleAsync())).Should().Be(1);
    }

    [Fact]
    [Trait("Decision", "D63")]
    public async Task Given_AnOrderPlaced_When_PlacingOrder_Then_TheStudentIsEmailedAConfirmationInThePagesLanguage()
    {
        var dish = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, dish.Id);
        var studentId = await _student.AccountIdAsync();
        var email = await _factory.InDatabaseAsync(db => db.Accounts.AsNoTracking().Where(account => account.Id == studentId).Select(account => account.Email).SingleAsync());
        var request = ApiClientExtensions.OrderRequest(Today, dish.Id) with { Language = "fr" };

        var response = await _student.PostAsJsonAsync(ApiClientExtensions.Orders, request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var mails = Directory.GetFiles(_factory.MailDirectory, "*.eml").Select(File.ReadAllText).ToArray();
        mails.Should().ContainSingle().Which.Should().Contain($"To: {email}").And.Contain("du lundi 2 novembre 2026");
    }

    [Fact]
    public async Task Given_AnotherStudentsIdInTheBody_When_PlacingOrder_Then_TheOrderIsTheSignedInStudents()
    {
        var dish = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, dish.Id);
        var someoneElse = Guid.CreateVersion7();
        var body = new { studentId = someoneElse, menuDate = Today, pickupStart = new TimeOnly(12, 0), lines = new[] { new { menuItemId = dish.Id, quantity = 1 } } };

        var response = await _student.PostAsJsonAsync(ApiClientExtensions.Orders, body);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var studentId = await _student.AccountIdAsync();
        (await response.Content.ReadFromJsonAsync<PlaceOrderResponse>())!.StudentId.Should().Be(studentId);
        (await _factory.InDatabaseAsync(db => db.Orders.AsNoTracking().SingleAsync())).StudentId.Should().Be(studentId);
    }

    [Fact]
    public async Task Given_NoLines_When_PlacingOrder_Then_Returns400EvenWithoutAMenu()
    {
        var request = new PlaceOrderRequest(Today, new TimeOnly(12, 0), []);

        var response = await _student.PostAsJsonAsync(ApiClientExtensions.Orders, request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Order.EmptyLines");
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R1")]
    public async Task Given_CutoffPassed_When_PlacingOrder_Then_Returns422AndStoresNothing()
    {
        var dish = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, dish.Id);
        _factory.Clock.Advance(TimeSpan.FromMinutes(30));

        var response = await _student.PostAsJsonAsync(ApiClientExtensions.Orders, ApiClientExtensions.OrderRequest(Today, dish.Id));

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("Order.OrdersClosed");
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R11")]
    public async Task Given_ActiveOrderForTheDate_When_TheStudentOrdersAgain_Then_Returns409AndKeepsOneOrder()
    {
        var dish = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, dish.Id);
        await _student.PlaceOrderAsync(Today, dish.Id);

        var response = await _student.PostAsJsonAsync(ApiClientExtensions.Orders, ApiClientExtensions.OrderRequest(Today, dish.Id));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ReadProblemCodeAsync()).Should().Be("Order.AlreadyExists");
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(1);
        (await _factory.InDatabaseAsync(db => db.Set<DailyMenuEntry>().Select(entry => entry.PortionsLeft).SingleAsync())).Should().Be(9);
    }

    [Fact]
    [Trait("Rule", "R11")]
    public async Task Given_CancelledOrderForTheDate_When_TheStudentOrdersAgain_Then_Returns201()
    {
        var dish = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, dish.Id);
        var first = await _student.PlaceOrderAsync(Today, dish.Id);
        await _student.CancelOrderAsync(first.Id);

        var response = await _student.PostAsJsonAsync(ApiClientExtensions.Orders, ApiClientExtensions.OrderRequest(Today, dish.Id));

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
        var dish = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, dish.Id);
        var studentId = await _student.AccountIdAsync();
        await _student.PlaceOrderAsync(Today, dish.Id);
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
        var soup = await _manager.CreateMenuItemAsync("Soup");
        var oldSoup = await _manager.CreateMenuItemAsync("Old soup");
        await _manager.PublishMenuAsync(Today, soup.Id);
        await _manager.PutAsJsonAsync($"{ApiClientExtensions.MenuItems}/{oldSoup.Id}", new UpdateMenuItemRequest("Old soup", "Soup", 10m, false));

        var response = await _student.PostAsJsonAsync(ApiClientExtensions.Orders, ApiClientExtensions.OrderRequest(Today, oldSoup.Id));

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("MenuItem.Inactive");
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R4")]
    public async Task Given_DishNotOnTheMenu_When_PlacingOrder_Then_Returns422AndStoresNothing()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup");
        var pasta = await _manager.CreateMenuItemAsync("Pasta");
        await _manager.PublishMenuAsync(Today, soup.Id);

        var response = await _student.PostAsJsonAsync(ApiClientExtensions.Orders, ApiClientExtensions.OrderRequest(Today, pasta.Id));

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("DailyMenu.ItemNotOnMenu");
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R4")]
    public async Task Given_InsufficientStock_When_PlacingOrder_Then_Returns409AndKeepsStock()
    {
        // R29 set aside (D61): this test is about stock, so one order may take the whole dish.
        using var factory = new CanteenApiFactory(CanteenApiFactory.WholeDishShare);
        var manager = await factory.CreateClientAsAsync(AccountRole.Manager);
        var student = await factory.CreateClientAsAsync(AccountRole.Student);
        var dish = await manager.CreateMenuItemAsync("Soup");
        await manager.PublishMenuAsync(Today, dish.Id);
        (await (await factory.CreateStudentAsync()).PostAsJsonAsync(ApiClientExtensions.Orders, Portions(dish.Id, 9))).EnsureSuccessStatusCode();

        var response = await student.PostAsJsonAsync(ApiClientExtensions.Orders, Portions(dish.Id, 2));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ReadProblemCodeAsync()).Should().Be("DailyMenu.SoldOut");
        (await factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(1);
        (await factory.InDatabaseAsync(db => db.Set<DailyMenuEntry>().Select(entry => entry.PortionsLeft).SingleAsync())).Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R19")]
    public async Task Given_SoldOutDishAskedForTwice_When_PlacingOrder_Then_RecordsOneRefusalWithThePortionsFirstAskedFor()
    {
        // R29 set aside (D61): this test is about stock, so one order may take the whole dish.
        using var factory = new CanteenApiFactory(CanteenApiFactory.WholeDishShare);
        var manager = await factory.CreateClientAsAsync(AccountRole.Manager);
        var student = await factory.CreateClientAsAsync(AccountRole.Student);
        var dish = await manager.CreateMenuItemAsync("Soup");
        await manager.PublishMenuAsync(Today, dish.Id);
        var studentId = await student.AccountIdAsync();
        (await (await factory.CreateStudentAsync()).PostAsJsonAsync(ApiClientExtensions.Orders, Portions(dish.Id, 9))).EnsureSuccessStatusCode();

        var first = await student.PostAsJsonAsync(ApiClientExtensions.Orders, Portions(dish.Id, 2));
        var retry = await student.PostAsJsonAsync(ApiClientExtensions.Orders, Portions(dish.Id, 3));

        (first.StatusCode, retry.StatusCode).Should().Be((HttpStatusCode.Conflict, HttpStatusCode.Conflict));
        var refusals = await factory.InDatabaseAsync(db => db.SoldOutRefusals.AsNoTracking().ToListAsync());
        refusals.Should().ContainSingle().Which.Should().BeEquivalentTo(new { MenuDate = Today, MenuItemId = dish.Id, StudentId = studentId, Portions = 2 });
        refusals[0].AtUtc.Kind.Should().Be(DateTimeKind.Utc);
        (await factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R19")]
    public async Task Given_DishNotOnTheMenu_When_PlacingOrder_Then_RecordsNoRefusal()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup");
        var pasta = await _manager.CreateMenuItemAsync("Pasta");
        await _manager.PublishMenuAsync(Today, soup.Id);

        var response = await _student.PostAsJsonAsync(ApiClientExtensions.Orders, ApiClientExtensions.OrderRequest(Today, pasta.Id));

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await _factory.InDatabaseAsync(db => db.SoldOutRefusals.CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R3")]
    public async Task Given_SlotNotOnTheMenu_When_PlacingOrder_Then_Returns422AndStoresNothing()
    {
        var dish = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, dish.Id);
        var request = new PlaceOrderRequest(Today, new TimeOnly(13, 0), [new PlaceOrderLineRequest(dish.Id, 1)]);

        var response = await _student.PostAsJsonAsync(ApiClientExtensions.Orders, request);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("PickupSlot.NotFound");
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(0);
        (await _factory.InDatabaseAsync(db => db.Set<DailyMenuEntry>().Select(entry => entry.PortionsLeft).SingleAsync())).Should().Be(10);
    }

    [Fact]
    [Trait("Rule", "R3")]
    public async Task Given_FullSlot_When_PlacingOrder_Then_Returns409AndKeepsOneBooking()
    {
        var dish = await _manager.CreateMenuItemAsync("Soup");
        var publish = await _manager.PostAsJsonAsync(
            ApiClientExtensions.DailyMenus,
            new PublishDailyMenuRequest(Today, [new MenuEntryRequest(dish.Id, 10)], [ApiClientExtensions.Noon(capacity: 1)]));
        publish.EnsureSuccessStatusCode();
        await (await _factory.CreateStudentAsync()).PlaceOrderAsync(Today, dish.Id);

        var response = await _student.PostAsJsonAsync(ApiClientExtensions.Orders, ApiClientExtensions.OrderRequest(Today, dish.Id));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ReadProblemCodeAsync()).Should().Be("PickupSlot.Full");
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(1);
        (await _factory.InDatabaseAsync(db => db.Set<PickupSlot>().Select(slot => slot.Booked).SingleAsync())).Should().Be(1);
        (await _factory.InDatabaseAsync(db => db.Set<DailyMenuEntry>().Select(entry => entry.PortionsLeft).SingleAsync())).Should().Be(9);
    }

    [Fact]
    [Trait("Rule", "R28")]
    public async Task Given_ACartForTheDayAndTomorrow_When_PlacingTheOrder_Then_DeletesOnlyThatDaysCart()
    {
        var dish = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, dish.Id);
        await _manager.PublishMenuAsync(Today.AddDays(1), dish.Id);
        (await _student.SaveCartAsync(Today, new TimeOnly(12, 0), (dish.Id, 1))).EnsureSuccessStatusCode();
        (await _student.SaveCartAsync(Today.AddDays(1), null, (dish.Id, 1))).EnsureSuccessStatusCode();

        var response = await _student.PostAsJsonAsync(ApiClientExtensions.Orders, ApiClientExtensions.OrderRequest(Today, dish.Id));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        (await _factory.InDatabaseAsync(db => db.Carts.AsNoTracking().Select(cart => cart.MenuDate).ToListAsync()))
            .Should().Equal(Today.AddDays(1));
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R28")]
    public async Task Given_ACartForTheDay_When_TheOrderIsRefused_Then_KeepsTheCart()
    {
        var dish = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, dish.Id);
        (await _student.SaveCartAsync(Today, new TimeOnly(12, 0), (dish.Id, 2))).EnsureSuccessStatusCode();

        var response = await _student.PostAsJsonAsync(ApiClientExtensions.Orders, Portions(dish.Id, 3));

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("Order.TooManyPortions");
        (await _factory.InDatabaseAsync(db => db.Carts.CountAsync())).Should().Be(1);
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R29")]
    public async Task Given_TheShareOfADish_When_PlacingOrder_Then_Returns201()
    {
        var dish = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, dish.Id);
        var request = new PlaceOrderRequest(Today, new TimeOnly(12, 0), [new PlaceOrderLineRequest(dish.Id, 2)]);

        var response = await _student.PostAsJsonAsync(ApiClientExtensions.Orders, request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        (await _factory.InDatabaseAsync(db => db.Set<DailyMenuEntry>().Select(entry => entry.PortionsLeft).SingleAsync())).Should().Be(8);
    }

    [Fact]
    [Trait("Rule", "R29")]
    public async Task Given_MoreThanTheShareOfADish_When_PlacingOrder_Then_Returns422TooManyPortionsAndKeepsStock()
    {
        var dish = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, dish.Id);
        var request = new PlaceOrderRequest(Today, new TimeOnly(12, 0), [new PlaceOrderLineRequest(dish.Id, 3)]);

        var response = await _student.PostAsJsonAsync(ApiClientExtensions.Orders, request);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("Order.TooManyPortions");
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(0);
        (await _factory.InDatabaseAsync(db => db.SoldOutRefusals.CountAsync())).Should().Be(0);
        (await _factory.InDatabaseAsync(db => db.Set<DailyMenuEntry>().Select(entry => entry.PortionsLeft).SingleAsync())).Should().Be(10);
    }

    [Fact]
    public async Task Given_ANullLine_When_PlacingOrder_Then_Returns400Malformed()
    {
        var body = new { menuDate = Today, pickupStart = new TimeOnly(12, 0), lines = new object?[] { null } };

        var response = await _student.PostAsJsonAsync(ApiClientExtensions.Orders, body);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Request.Malformed");
    }

    private static PlaceOrderRequest Portions(Guid dishId, int quantity) =>
        new(Today, new TimeOnly(12, 0), [new PlaceOrderLineRequest(dishId, quantity)]);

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
}
