using CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;
using CampusCanteen.Api.Features.Orders.GetMyOrders;
using CampusCanteen.Api.Features.Orders.PlaceOrder;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.IntegrationTests.Features.Orders.GetMyOrders;

public sealed class GetMyOrdersEndpointTests : IAsyncLifetime, IDisposable
{
    private static readonly DateOnly Monday = new(2026, 11, 2);
    private static readonly DateOnly Tuesday = Monday.AddDays(1);
    private static readonly DateOnly Wednesday = Monday.AddDays(2);

    // A page of 2, so three orders already need a second page.
    private readonly CanteenApiFactory _factory = new(("Canteen:OrdersPageSize", "2"));
    private HttpClient _manager = null!;
    private HttpClient _student = null!;
    private Guid _studentId;

    [Fact]
    public async Task Given_OrdersOnTwoDays_When_Listing_Then_Returns200NewestFirstWithDishNamesAndOnlyThatStudentsOrders()
    {
        var soup = await _manager.CreateMenuItemAsync("Tomato soup");
        await _manager.PublishMenuAsync(Monday, soup.Id);
        await _manager.PublishMenuAsync(Tuesday, soup.Id);
        var monday = await _student.PlaceOrderAsync(Monday, soup.Id);
        await _student.CancelOrderAsync(monday.Id);
        var tuesday = await _student.PlaceOrderAsync(Tuesday, soup.Id);
        await (await _factory.CreateStudentAsync()).PlaceOrderAsync(Tuesday, soup.Id);

        var response = await _student.GetAsync(ApiClientExtensions.MyOrders);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetMyOrdersResponse>();
        body!.Items.Select(item => (item.Id, item.MenuDate, item.Status)).Should().Equal(
            (tuesday.Id, Tuesday, "Placed"),
            (monday.Id, Monday, "Cancelled"));
        body.Items[0].PickupStart.Should().Be(new TimeOnly(12, 0));
        body.Items[0].PickupEnd.Should().Be(new TimeOnly(12, 15));
        body.Items[0].Lines.Should().Equal(new GetMyOrdersLineResponse(soup.Id, "Tomato soup", 1, null, 10m));
        body.Items.Should().OnlyContain(item => item.Payment == "AtCounter" && item.Total == 10m);
        body.Items.Should().OnlyContain(item => !item.CanRate);
        body.TotalCount.Should().Be(2);
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync(order => order.StudentId == _studentId))).Should().Be(body.TotalCount);
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync(order => order.Status == OrderStatus.Placed))).Should().Be(2);
    }

    [Fact]
    [Trait("Rule", "R31")]
    public async Task Given_APickedUpOrderWithOneDishRated_When_Listing_Then_GivesEachLineItsRatingAndTheOrderCanRate()
    {
        var soup = await _manager.CreateMenuItemAsync("Tomato soup");
        var pasta = await _manager.CreateMenuItemAsync("Pasta");
        await _manager.PublishMenuAsync(Monday, soup.Id, pasta.Id);
        var order = await _student.PostAsJsonAsync(ApiClientExtensions.Orders, new PlaceOrderRequest(
            Monday, new TimeOnly(12, 0), [new PlaceOrderLineRequest(soup.Id, 1), new PlaceOrderLineRequest(pasta.Id, 1)]));
        var orderId = (await order.Content.ReadFromJsonAsync<PlaceOrderResponse>())!.Id;
        await (await _factory.CreateClientAsAsync(AccountRole.CounterStaff)).MarkPickedUpAsync(orderId);
        await _student.RateAsync(orderId, (pasta.Id, false));

        var response = await _student.GetAsync(ApiClientExtensions.MyOrders);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var item = (await response.Content.ReadFromJsonAsync<GetMyOrdersResponse>())!.Items.Should().ContainSingle().Subject;
        item.CanRate.Should().BeTrue();
        item.Lines.Should().BeEquivalentTo([
            new GetMyOrdersLineResponse(soup.Id, "Tomato soup", 1, null, 10m),
            new GetMyOrdersLineResponse(pasta.Id, "Pasta", 1, false, 10m)]);
        (await _factory.InDatabaseAsync(db => db.DishRatings.AsNoTracking().SingleAsync())).Liked.Should().BeFalse();
    }

    [Fact]
    [Trait("Rule", "R32")]
    public async Task Given_AWalletOrderWhoseDishPriceChangedSince_When_Listing_Then_GivesItsPaymentAndTheTotalAtItsOwnPrices()
    {
        var soup = await _manager.CreateMenuItemAsync("Tomato soup", 6.5m);
        await _manager.PublishMenuAsync(Monday, soup.Id);
        await _factory.FundWalletAsync(_studentId, 20m);
        var order = await _student.PostAsJsonAsync(ApiClientExtensions.Orders, new PlaceOrderRequest(
            Monday, new TimeOnly(12, 0), [new PlaceOrderLineRequest(soup.Id, 2)], Payment: "Wallet"));
        order.EnsureSuccessStatusCode();
        (await _manager.PutAsJsonAsync(
            $"{ApiClientExtensions.MenuItems}/{soup.Id}",
            new UpdateMenuItemRequest("Tomato soup", soup.Category, 9m, true))).EnsureSuccessStatusCode();

        var response = await _student.GetAsync(ApiClientExtensions.MyOrders);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var item = (await response.Content.ReadFromJsonAsync<GetMyOrdersResponse>())!.Items.Should().ContainSingle().Subject;
        (item.Payment, item.Total).Should().Be(("Wallet", 13m));
        item.Lines.Should().Equal(new GetMyOrdersLineResponse(soup.Id, "Tomato soup", 2, null, 6.5m));
        (await _factory.BalanceAsync(_studentId)).Should().Be(7m);
    }

    [Fact]
    public async Task Given_OrdersOnTwoDays_When_FilteringToOneDay_Then_ReturnsOnlyThatDay()
    {
        var soup = await _manager.CreateMenuItemAsync("Tomato soup");
        await _manager.PublishMenuAsync(Monday, soup.Id);
        await _manager.PublishMenuAsync(Tuesday, soup.Id);
        await _student.PlaceOrderAsync(Monday, soup.Id);
        var tuesday = await _student.PlaceOrderAsync(Tuesday, soup.Id);

        var response = await _student.GetAsync($"{ApiClientExtensions.MyOrders}?from={Tuesday:yyyy-MM-dd}&to={Tuesday:yyyy-MM-dd}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetMyOrdersResponse>();
        body!.Items.Should().ContainSingle(item => item.Id == tuesday.Id);
        body.TotalCount.Should().Be(1);
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync(order => order.StudentId == _studentId && order.MenuDate == Tuesday))).Should().Be(body.TotalCount);
    }

    [Fact]
    public async Task Given_MoreOrdersThanOnePage_When_ReadingTheSecondPage_Then_ItContinuesTheFirstWithoutOverlap()
    {
        var soup = await _manager.CreateMenuItemAsync("Tomato soup");
        await _manager.PublishMenuAsync(Monday, soup.Id);
        await _manager.PublishMenuAsync(Tuesday, soup.Id);
        await _manager.PublishMenuAsync(Wednesday, soup.Id);
        var monday = await _student.PlaceOrderAsync(Monday, soup.Id);
        var tuesday = await _student.PlaceOrderAsync(Tuesday, soup.Id);
        var wednesday = await _student.PlaceOrderAsync(Wednesday, soup.Id);

        var first = await _student.GetFromJsonAsync<GetMyOrdersResponse>(ApiClientExtensions.MyOrders);
        var response = await _student.GetAsync($"{ApiClientExtensions.MyOrders}?page=2");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var second = await response.Content.ReadFromJsonAsync<GetMyOrdersResponse>();
        first!.Items.Select(item => item.Id).Should().Equal(wednesday.Id, tuesday.Id);
        second!.Items.Select(item => item.Id).Should().Equal(monday.Id);
        second.Page.Should().Be(2);
        second.PageSize.Should().Be(2);
        second.TotalCount.Should().Be(3);
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync(order => order.StudentId == _studentId))).Should().Be(3);
    }

    [Fact]
    public async Task Given_StudentWithoutOrders_When_Listing_Then_Returns200WithAnEmptyPage()
    {
        var response = await _student.GetAsync(ApiClientExtensions.MyOrders);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetMyOrdersResponse>();
        body!.Items.Should().BeEmpty();
        body.TotalCount.Should().Be(0);
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(0);
    }

    [Theory]
    [InlineData("?from=2026-11-03&to=2026-11-02", "Order.InvalidDateRange")]
    [InlineData("?page=0", "Order.InvalidPage")]
    public async Task Given_FilterTheQueryCannotUse_When_Listing_Then_Returns400WithItsCode(string queryString, string expectedCode)
    {
        var response = await _student.GetAsync(ApiClientExtensions.MyOrders + queryString);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be(expectedCode);
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(0);
    }

    public async Task InitializeAsync()
    {
        _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);
        _student = await _factory.CreateStudentAsync();
        _studentId = await _student.AccountIdAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose()
    {
        _factory.Dispose();
    }
}
