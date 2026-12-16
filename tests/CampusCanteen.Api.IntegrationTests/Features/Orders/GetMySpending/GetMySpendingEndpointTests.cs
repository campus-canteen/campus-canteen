using System.Text.Json;

using CampusCanteen.Api.Features.Orders.GetMySpending;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.IntegrationTests.Features.Orders.GetMySpending;

/// <summary>
/// Route 55 over HTTP (UC-40, R38): what the signed-in student paid for their orders, per month and by method, with the
/// dishes they paid for most. The student starts with <see cref="Funded"/> RON in the wallet, so what the wallet lost is
/// checked against what the answer says was paid by wallet.
/// </summary>
[Trait("Rule", "R38")]
public sealed class GetMySpendingEndpointTests : IAsyncLifetime, IDisposable
{
    private const decimal Funded = 200m;

    private static readonly DateOnly Monday = new(2026, 11, 2);
    private static readonly DateOnly Tuesday = Monday.AddDays(1);
    private static readonly DateOnly Wednesday = Monday.AddDays(2);
    private static readonly TimeOnly Noon = new(12, 0);

    private readonly CanteenApiFactory _factory = new();
    private HttpClient _manager = null!;
    private HttpClient _counter = null!;
    private HttpClient _student = null!;
    private Guid _studentId;

    [Fact]
    public async Task Given_AWalletOrderPlacedForALaterDay_When_ReadingSpending_Then_Returns200WithItsTotalPaidByWallet()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup", 10m);
        await _manager.PublishMenuAsync(Tuesday, soup.Id);
        await _student.PlaceOrderAsync(Tuesday, soup.Id, "Wallet");

        var response = await _student.GetAsync(ApiClientExtensions.MySpendingFor(Monday, Tuesday));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetMySpendingResponse>();
        body.Should().BeEquivalentTo(new { From = Monday, To = Tuesday, Total = 10m, Wallet = 10m, AtCounter = 0m, Orders = 1 });
        body!.Months.Should().Equal(new GetMySpendingMonthResponse("2026-11", Total: 10m, Wallet: 10m, AtCounter: 0m, Orders: 1));
        body.TopDishes.Should().Equal(new GetMySpendingDishResponse(soup.Id, "Soup", 1, 10m));
        (await _factory.BalanceAsync(_studentId)).Should().Be(Funded - body.Wallet);
    }

    [Fact]
    [Trait("Rule", "R20")]
    public async Task Given_AWalletOrderChanged_When_ReadingSpending_Then_CountsItsCurrentTotal()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup", 10m);
        var cake = await _manager.CreateMenuItemAsync("Cake", 7.25m);
        await _manager.PublishMenuAsync(Monday, soup.Id, cake.Id);
        var order = await _student.PlaceOrderAsync(Monday, soup.Id, "Wallet");
        (await _student.UpdateOrderAsync(order.Id, Noon, (soup.Id, 2), (cake.Id, 1))).EnsureSuccessStatusCode();

        var response = await _student.GetAsync(ApiClientExtensions.MySpendingFor(Monday, Monday));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetMySpendingResponse>();
        body.Should().BeEquivalentTo(new { Total = 27.25m, Wallet = 27.25m, AtCounter = 0m, Orders = 1 });
        body!.TopDishes.Should().Equal(
            new GetMySpendingDishResponse(soup.Id, "Soup", 2, 20m),
            new GetMySpendingDishResponse(cake.Id, "Cake", 1, 7.25m));
        (await _factory.BalanceAsync(_studentId)).Should().Be(Funded - 27.25m);
    }

    [Fact]
    public async Task Given_AWalletOrderCancelled_When_ReadingSpending_Then_CountsNothing()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup", 10m);
        await _manager.PublishMenuAsync(Monday, soup.Id);
        var order = await _student.PlaceOrderAsync(Monday, soup.Id, "Wallet");
        (await _student.CancelOrderAsync(order.Id)).EnsureSuccessStatusCode();

        var response = await _student.GetAsync(ApiClientExtensions.MySpendingFor(Monday, Monday));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetMySpendingResponse>();
        body.Should().BeEquivalentTo(new { Total = 0m, Wallet = 0m, AtCounter = 0m, Orders = 0 });
        body!.Months.Should().Equal(new GetMySpendingMonthResponse("2026-11", 0m, 0m, 0m, 0));
        body.TopDishes.Should().BeEmpty();
        (await _factory.BalanceAsync(_studentId)).Should().Be(Funded);
    }

    [Fact]
    public async Task Given_AWalletOrderMarkedNoShow_When_ReadingSpending_Then_StillCountsItsCharge()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup", 10m);
        await _manager.PublishMenuAsync(Monday, soup.Id);
        var order = await _student.PlaceOrderAsync(Monday, soup.Id, "Wallet");
        _factory.Clock.Advance(TimeSpan.FromHours(3));
        (await _counter.MarkNoShowAsync(order.Id)).EnsureSuccessStatusCode();

        var response = await _student.GetAsync(ApiClientExtensions.MySpendingFor(Monday, Monday));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetMySpendingResponse>();
        body.Should().BeEquivalentTo(new { Total = 10m, Wallet = 10m, AtCounter = 0m, Orders = 1 });
        body!.TopDishes.Should().Equal(new GetMySpendingDishResponse(soup.Id, "Soup", 1, 10m));
        (await _factory.BalanceAsync(_studentId)).Should().Be(Funded - 10m);
        (await StatusOfAsync(order.Id)).Should().Be(OrderStatus.NoShow);
    }

    [Fact]
    public async Task Given_AtCounterOrdersOnePickedUpAndOneNot_When_ReadingSpending_Then_CountsOnlyThePickedUpOne()
    {
        var stew = await _manager.CreateMenuItemAsync("Stew", 12.50m);
        var cake = await _manager.CreateMenuItemAsync("Cake", 7.25m);
        await _manager.PublishMenuAsync(Monday, stew.Id);
        await _manager.PublishMenuAsync(Tuesday, cake.Id);
        var pickedUp = await _student.PlaceOrderAsync(Monday, stew.Id);
        var placed = await _student.PlaceOrderAsync(Tuesday, cake.Id);
        (await _counter.MarkPickedUpAsync(pickedUp.Id)).EnsureSuccessStatusCode();

        var response = await _student.GetAsync(ApiClientExtensions.MySpendingFor(Monday, Tuesday));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetMySpendingResponse>();
        body.Should().BeEquivalentTo(new { Total = 12.50m, Wallet = 0m, AtCounter = 12.50m, Orders = 1 });
        body!.Months.Should().Equal(new GetMySpendingMonthResponse("2026-11", Total: 12.50m, Wallet: 0m, AtCounter: 12.50m, Orders: 1));
        body.TopDishes.Should().Equal(new GetMySpendingDishResponse(stew.Id, "Stew", 1, 12.50m));
        (await StatusOfAsync(pickedUp.Id)).Should().Be(OrderStatus.PickedUp);
        (await StatusOfAsync(placed.Id)).Should().Be(OrderStatus.Placed);
        (await _factory.BalanceAsync(_studentId)).Should().Be(Funded);
    }

    [Fact]
    [Trait("Rule", "R27")]
    public async Task Given_AnAtCounterOrderWhosePickupWasUndone_When_ReadingSpending_Then_CountsNothing()
    {
        var stew = await _manager.CreateMenuItemAsync("Stew", 12.50m);
        await _manager.PublishMenuAsync(Monday, stew.Id);
        var order = await _student.PlaceOrderAsync(Monday, stew.Id);
        (await _counter.MarkPickedUpAsync(order.Id)).EnsureSuccessStatusCode();
        (await _counter.UndoOrderMarkAsync(order.Id)).EnsureSuccessStatusCode();

        var response = await _student.GetAsync(ApiClientExtensions.MySpendingFor(Monday, Monday));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetMySpendingResponse>();
        body.Should().BeEquivalentTo(new { Total = 0m, Wallet = 0m, AtCounter = 0m, Orders = 0 });
        body!.TopDishes.Should().BeEmpty();
        (await StatusOfAsync(order.Id)).Should().Be(OrderStatus.Placed);
    }

    [Fact]
    public async Task Given_PaidOrdersInTwoMonths_When_ReadingFromOctoberToJanuary_Then_GivesEveryMonthInOrderAndTheirSums()
    {
        var secondOfDecember = new DateOnly(2026, 12, 2);
        var newYearsEve = new DateOnly(2026, 12, 31);
        var soup = await _manager.CreateMenuItemAsync("Soup", 10m);
        var stew = await _manager.CreateMenuItemAsync("Stew", 12.50m);
        var cake = await _manager.CreateMenuItemAsync("Cake", 7.25m);
        await _manager.PublishMenuAsync(Monday, soup.Id, stew.Id, cake.Id);
        await _manager.PublishMenuAsync(Tuesday, soup.Id, stew.Id, cake.Id);
        await _manager.PublishMenuAsync(secondOfDecember, soup.Id, stew.Id, cake.Id);
        await _manager.PublishMenuAsync(newYearsEve, soup.Id, stew.Id, cake.Id);
        await _student.PlaceOrderAsync(newYearsEve, cake.Id, "Wallet");
        await _student.PlaceOrderAsync(secondOfDecember, "Wallet", (soup.Id, 2));
        await _student.PlaceOrderAsync(Tuesday, stew.Id, "Wallet");
        var atCounter = await _student.PlaceOrderAsync(Monday, soup.Id);
        (await _counter.MarkPickedUpAsync(atCounter.Id)).EnsureSuccessStatusCode();

        var response = await _student.GetAsync(
            ApiClientExtensions.MySpendingFor(new DateOnly(2026, 10, 15), new DateOnly(2027, 1, 15)));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetMySpendingResponse>();
        body.Should().BeEquivalentTo(new
        {
            From = new DateOnly(2026, 10, 15),
            To = new DateOnly(2027, 1, 15),
            Total = 49.75m,
            Wallet = 39.75m,
            AtCounter = 10m,
            Orders = 4,
        });
        body!.Months.Should().Equal(
            new GetMySpendingMonthResponse("2026-10", Total: 0m, Wallet: 0m, AtCounter: 0m, Orders: 0),
            new GetMySpendingMonthResponse("2026-11", Total: 22.50m, Wallet: 12.50m, AtCounter: 10m, Orders: 2),
            new GetMySpendingMonthResponse("2026-12", Total: 27.25m, Wallet: 27.25m, AtCounter: 0m, Orders: 2),
            new GetMySpendingMonthResponse("2027-01", Total: 0m, Wallet: 0m, AtCounter: 0m, Orders: 0));
        body.TopDishes.Should().Equal(
            new GetMySpendingDishResponse(soup.Id, "Soup", 3, 30m),
            new GetMySpendingDishResponse(stew.Id, "Stew", 1, 12.50m),
            new GetMySpendingDishResponse(cake.Id, "Cake", 1, 7.25m));
        (await _factory.BalanceAsync(_studentId)).Should().Be(Funded - body.Wallet);
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync(order => order.StudentId == _studentId))).Should().Be(body.Orders);
    }

    [Fact]
    public async Task Given_OtherStudentsPaidOrders_When_ReadingSpending_Then_ShowsOnlyTheirOwn()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup", 10m);
        var stew = await _manager.CreateMenuItemAsync("Stew", 12.50m);
        var cake = await _manager.CreateMenuItemAsync("Cake", 7.25m);
        await _manager.PublishMenuAsync(Monday, soup.Id, stew.Id, cake.Id);
        var byWallet = await _factory.CreateStudentAsync();
        var byWalletId = await byWallet.AccountIdAsync();
        await _factory.FundWalletAsync(byWalletId, 100m);
        await byWallet.PlaceOrderAsync(Monday, "Wallet", (stew.Id, 2));
        var atCounter = await (await _factory.CreateStudentAsync()).PlaceOrderAsync(Monday, cake.Id);
        (await _counter.MarkPickedUpAsync(atCounter.Id)).EnsureSuccessStatusCode();
        await _student.PlaceOrderAsync(Monday, soup.Id, "Wallet");

        // A student id in the query string is not read: the student is the signed-in one (D42).
        var response = await _student.GetAsync($"{ApiClientExtensions.MySpendingFor(Monday, Monday)}&studentId={byWalletId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetMySpendingResponse>();
        body.Should().BeEquivalentTo(new { Total = 10m, Wallet = 10m, AtCounter = 0m, Orders = 1 });
        body!.TopDishes.Should().Equal(new GetMySpendingDishResponse(soup.Id, "Soup", 1, 10m));
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(3);
    }

    [Fact]
    public async Task Given_SixDishesPaid_When_ReadingSpending_Then_ListsTheFiveWithTheMostMoneyAndStillCountsAllSix()
    {
        var one = await _manager.CreateMenuItemAsync("One", 1m);
        var two = await _manager.CreateMenuItemAsync("Two", 2m);
        var three = await _manager.CreateMenuItemAsync("Three", 3m);
        var four = await _manager.CreateMenuItemAsync("Four", 4m);
        var five = await _manager.CreateMenuItemAsync("Five", 5m);
        var six = await _manager.CreateMenuItemAsync("Six", 6m);
        await _manager.PublishMenuAsync(Monday, one.Id, two.Id, three.Id, four.Id, five.Id, six.Id);
        await _student.PlaceOrderAsync(Monday, "Wallet", (one.Id, 1), (two.Id, 1), (three.Id, 1), (four.Id, 1), (five.Id, 1), (six.Id, 1));

        var response = await _student.GetAsync(ApiClientExtensions.MySpendingFor(Monday, Monday));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetMySpendingResponse>();
        body!.TopDishes.Should().Equal(
            new GetMySpendingDishResponse(six.Id, "Six", 1, 6m),
            new GetMySpendingDishResponse(five.Id, "Five", 1, 5m),
            new GetMySpendingDishResponse(four.Id, "Four", 1, 4m),
            new GetMySpendingDishResponse(three.Id, "Three", 1, 3m),
            new GetMySpendingDishResponse(two.Id, "Two", 1, 2m));
        body.Should().BeEquivalentTo(new { Total = 21m, Wallet = 21m, AtCounter = 0m, Orders = 1 });
        (await _factory.BalanceAsync(_studentId)).Should().Be(Funded - 21m);
    }

    [Fact]
    public async Task Given_APaidOrderInTheSecondOfTwoMonths_When_ReadingSpending_Then_TheJsonHasExactlyTheDocumentedShape()
    {
        var stew = await _manager.CreateMenuItemAsync("Stew", 12.50m);
        await _manager.PublishMenuAsync(Monday, stew.Id);
        await _student.PlaceOrderAsync(Monday, "Wallet", (stew.Id, 2));

        var response = await _student.GetAsync(
            ApiClientExtensions.MySpendingFor(new DateOnly(2026, 10, 1), new DateOnly(2026, 11, 30)));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = JsonElement.Parse(await response.Content.ReadAsByteArrayAsync());
        Names(json).Should().Equal("from", "to", "total", "wallet", "atCounter", "orders", "months", "topDishes");
        (json.GetProperty("from").GetString(), json.GetProperty("to").GetString()).Should().Be(("2026-10-01", "2026-11-30"));
        Money(json).Should().Be((25m, 25m, 0m, 1));
        var months = json.GetProperty("months");
        months.GetArrayLength().Should().Be(2);
        Names(months[0]).Should().Equal("month", "total", "wallet", "atCounter", "orders");
        (months[0].GetProperty("month").GetString(), Money(months[0])).Should().Be(("2026-10", (0m, 0m, 0m, 0)));
        (months[1].GetProperty("month").GetString(), Money(months[1])).Should().Be(("2026-11", (25m, 25m, 0m, 1)));
        var dishes = json.GetProperty("topDishes");
        dishes.GetArrayLength().Should().Be(1);
        Names(dishes[0]).Should().Equal("menuItemId", "name", "portions", "amount");
        dishes[0].GetProperty("menuItemId").GetGuid().Should().Be(stew.Id);
        dishes[0].GetProperty("name").GetString().Should().Be("Stew");
        dishes[0].GetProperty("portions").GetInt32().Should().Be(2);
        dishes[0].GetProperty("amount").ValueKind.Should().Be(JsonValueKind.Number);
        dishes[0].GetProperty("amount").GetDecimal().Should().Be(25m);
        (await _factory.BalanceAsync(_studentId)).Should().Be(Funded - 25m);
    }

    [Fact]
    public async Task Given_APaidDishThatNoLongerExists_When_ReadingSpending_Then_GivesItsIdWithANullName()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup", 10m);
        await _manager.PublishMenuAsync(Monday, soup.Id);
        await _student.PlaceOrderAsync(Monday, soup.Id, "Wallet");
        await _factory.DeleteDishesAsync(soup.Id);

        var response = await _student.GetAsync(ApiClientExtensions.MySpendingFor(Monday, Monday));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var dish = JsonElement.Parse(await response.Content.ReadAsByteArrayAsync()).GetProperty("topDishes")[0];
        dish.GetProperty("menuItemId").GetGuid().Should().Be(soup.Id);
        dish.GetProperty("name").ValueKind.Should().Be(JsonValueKind.Null);
        dish.GetProperty("amount").GetDecimal().Should().Be(10m);
        (await _factory.InDatabaseAsync(db => db.MenuItems.CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_NothingPaid_When_ReadingSpending_Then_Returns200WithEveryMonthAsZerosAndNoDish()
    {
        var response = await _student.GetAsync(
            ApiClientExtensions.MySpendingFor(new DateOnly(2026, 11, 30), new DateOnly(2026, 12, 1)));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetMySpendingResponse>();
        body.Should().BeEquivalentTo(new
        {
            From = new DateOnly(2026, 11, 30),
            To = new DateOnly(2026, 12, 1),
            Total = 0m,
            Wallet = 0m,
            AtCounter = 0m,
            Orders = 0,
        });
        body!.Months.Should().Equal(
            new GetMySpendingMonthResponse("2026-11", 0m, 0m, 0m, 0),
            new GetMySpendingMonthResponse("2026-12", 0m, 0m, 0m, 0));
        body.TopDishes.Should().BeEmpty();
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(0);
        (await _factory.BalanceAsync(_studentId)).Should().Be(Funded);
    }

    [Theory]
    [InlineData("2028-01-01", "2028-12-31", 12)]
    [InlineData("2026-11-02", "2027-11-02", 13)]
    public async Task Given_ThreeHundredSixtySixDaysBothIncluded_When_ReadingSpending_Then_Returns200WithEveryMonth(
        string from, string to, int months)
    {
        var response = await _student.GetAsync($"{ApiClientExtensions.MySpending}?from={from}&to={to}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetMySpendingResponse>();
        body!.Months.Should().HaveCount(months).And.OnlyContain(month => month.Total == 0m && month.Orders == 0);
        (body.Months[0].Month, body.Months[^1].Month).Should().Be((from[..7], to[..7]));
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(0);
    }

    [Theory]
    [InlineData("", "Spending.PeriodRequired")]
    [InlineData("?from=2026-11-02", "Spending.PeriodRequired")]
    [InlineData("?to=2026-11-02", "Spending.PeriodRequired")]
    [InlineData("?from=2026-11-03&to=2026-11-02", "Spending.InvalidPeriod")]
    [InlineData("?from=2028-01-01&to=2029-01-01", "Spending.PeriodTooLong")]
    [InlineData("?from=2026-11-02&to=2027-11-03", "Spending.PeriodTooLong")]
    [InlineData("?from=2026-13-45&to=2026-11-02", "Request.Malformed")]
    [InlineData("?from=2026-11-02&to=tomorrow", "Request.Malformed")]
    public async Task Given_AnInvalidPeriod_When_ReadingSpending_Then_Returns400WithItsCode(string query, string expectedCode)
    {
        var response = await _student.GetAsync(ApiClientExtensions.MySpending + query);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be(expectedCode);
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(0);
        (await _factory.BalanceAsync(_studentId)).Should().Be(Funded);
    }

    [Fact]
    [Trait("Rule", "R16")]
    public async Task Given_NoSession_When_ReadingSpending_Then_Returns401SignInRequired()
    {
        using var anonymous = _factory.CreateClient();

        var response = await anonymous.GetAsync(ApiClientExtensions.MySpendingFor(Monday, Monday));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await response.ReadProblemCodeAsync()).Should().Be("Auth.SignInRequired");
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(0);
    }

    [Theory]
    [Trait("Rule", "R16")]
    [InlineData(AccountRole.Manager)]
    [InlineData(AccountRole.CounterStaff)]
    [InlineData(AccountRole.Administrator)]
    public async Task Given_AStaffRole_When_ReadingSpending_Then_Returns403Forbidden(AccountRole role)
    {
        var staff = await _factory.CreateClientAsAsync(role);

        var response = await staff.GetAsync(ApiClientExtensions.MySpendingFor(Monday, Monday));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await response.ReadProblemCodeAsync()).Should().Be("Auth.Forbidden");
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(0);
    }

    public async Task InitializeAsync()
    {
        _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);
        _counter = await _factory.CreateClientAsAsync(AccountRole.CounterStaff);
        _student = await _factory.CreateStudentAsync();
        _studentId = await _student.AccountIdAsync();
        await _factory.FundWalletAsync(_studentId, Funded);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose() => _factory.Dispose();

    private static IEnumerable<string> Names(JsonElement json) => json.EnumerateObject().Select(property => property.Name);

    /// <summary>The four figures the answer and each of its months carry.</summary>
    private static (decimal Total, decimal Wallet, decimal AtCounter, int Orders) Money(JsonElement json) =>
        (json.GetProperty("total").GetDecimal(),
            json.GetProperty("wallet").GetDecimal(),
            json.GetProperty("atCounter").GetDecimal(),
            json.GetProperty("orders").GetInt32());

    private Task<OrderStatus> StatusOfAsync(Guid orderId) =>
        _factory.InDatabaseAsync(db => db.Orders.AsNoTracking().Where(order => order.Id == orderId).Select(order => order.Status).SingleAsync());
}
