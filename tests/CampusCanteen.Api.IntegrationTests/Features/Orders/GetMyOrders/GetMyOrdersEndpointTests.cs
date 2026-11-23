using CampusCanteen.Api.Features.Orders.GetMyOrders;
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
        body.Items[0].Lines.Should().Equal(new GetMyOrdersLineResponse(soup.Id, "Tomato soup", 1));
        body.TotalCount.Should().Be(2);
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync(order => order.StudentId == _studentId))).Should().Be(body.TotalCount);
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync(order => order.Status == OrderStatus.Placed))).Should().Be(2);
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
