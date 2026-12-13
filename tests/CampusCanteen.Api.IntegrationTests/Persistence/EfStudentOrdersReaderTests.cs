using CampusCanteen.Api.Features.Orders.PlaceOrder;
using CampusCanteen.Domain.Orders;
using CampusCanteen.Infrastructure.Persistence.Repositories;

namespace CampusCanteen.Api.IntegrationTests.Persistence;

/// <summary>
/// <see cref="EfStudentOrdersReader"/> on its own (teacher's review MIN-01, step F4): the data is arranged through the
/// API, then the reader is called directly and its filter, order, page, total, lines and ratings are pinned, with the SQL
/// commands it sends.
/// </summary>
public sealed class EfStudentOrdersReaderTests : IAsyncLifetime, IDisposable
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    private readonly CanteenApiFactory _factory = new();
    private HttpClient _manager = null!;

    [Fact]
    public async Task Given_NoOrders_When_Reading_Then_ReturnsAnEmptyPageAfterTwoCommands()
    {
        var (page, commands) = await _factory.ReadAsync(db => new EfStudentOrdersReader(db).GetAsync(Guid.CreateVersion7(), null, null, 0, 10));

        page.Orders.Should().BeEmpty();
        page.TotalCount.Should().Be(0);
        commands.Should().Be(2);
    }

    [Fact]
    [Trait("Rule", "R11")]
    public async Task Given_FourOrdersAndAnotherStudents_When_ReadingTheSecondPage_Then_NewestFirstWithTheTotalOfAll()
    {
        var soup = await _manager.CreateMenuItemAsync("Tomato soup");
        var days = Enumerable.Range(0, 4).Select(day => Monday.AddDays(day)).ToArray();
        await _manager.PublishMenuAsync(days[0], soup.Id);
        await _manager.PublishMenuAsync(days[1], soup.Id);
        await _manager.PublishMenuAsync(days[2], soup.Id);
        await _manager.PublishMenuAsync(days[3], soup.Id);
        var student = await _factory.CreateStudentAsync();
        await student.PlaceOrderAsync(days[0], soup.Id);
        var tuesday = await student.PlaceOrderAsync(days[1], soup.Id);
        var wednesday = await student.PlaceOrderAsync(days[2], soup.Id);
        await student.PlaceOrderAsync(days[3], soup.Id);
        await (await _factory.CreateStudentAsync()).PlaceOrderAsync(days[2], soup.Id);
        var studentId = await student.AccountIdAsync();

        var (page, commands) = await _factory.ReadAsync(db => new EfStudentOrdersReader(db).GetAsync(studentId, null, null, 1, 2));

        page.Orders.Select(order => order.Id).Should().Equal(wednesday.Id, tuesday.Id);
        page.TotalCount.Should().Be(4);
        commands.Should().Be(2);
    }

    [Fact]
    public async Task Given_OrdersOnFourDays_When_ReadingTuesdayToWednesday_Then_OnlyThoseAreCountedAndListed()
    {
        var soup = await _manager.CreateMenuItemAsync("Tomato soup");
        var days = Enumerable.Range(0, 4).Select(day => Monday.AddDays(day)).ToArray();
        await _manager.PublishMenuAsync(days[0], soup.Id);
        await _manager.PublishMenuAsync(days[1], soup.Id);
        await _manager.PublishMenuAsync(days[2], soup.Id);
        await _manager.PublishMenuAsync(days[3], soup.Id);
        var student = await _factory.CreateStudentAsync();
        await student.PlaceOrderAsync(days[0], soup.Id);
        await student.PlaceOrderAsync(days[1], soup.Id);
        await student.PlaceOrderAsync(days[2], soup.Id);
        await student.PlaceOrderAsync(days[3], soup.Id);
        var studentId = await student.AccountIdAsync();

        var (page, _) = await _factory.ReadAsync(db => new EfStudentOrdersReader(db).GetAsync(studentId, days[1], days[2], 0, 10));

        page.Orders.Select(order => order.MenuDate).Should().Equal(days[2], days[1]);
        page.TotalCount.Should().Be(2);
    }

    [Fact]
    [Trait("Rule", "R31")]
    public async Task Given_APickedUpOrderWithThreeDishesTwoRated_When_Reading_Then_EachLineHasItsNameQuantityRatingAndPrice()
    {
        var soup = await _manager.CreateMenuItemAsync("Tomato soup");
        var pasta = await _manager.CreateMenuItemAsync("Pasta", 12.5m);
        var cake = await _manager.CreateMenuItemAsync("Cake");
        await _manager.PublishMenuAsync(Monday, soup.Id, pasta.Id, cake.Id);
        var student = await _factory.CreateStudentAsync();
        var placed = await student.PostAsJsonAsync(ApiClientExtensions.Orders, new PlaceOrderRequest(
            Monday,
            new TimeOnly(12, 0),
            [new PlaceOrderLineRequest(soup.Id, 2), new PlaceOrderLineRequest(pasta.Id, 1), new PlaceOrderLineRequest(cake.Id, 1)]));
        var order = (await placed.Content.ReadFromJsonAsync<PlaceOrderResponse>())!;
        await (await _factory.CreateClientAsAsync(AccountRole.CounterStaff)).MarkPickedUpAsync(order.Id);
        await student.RateAsync(order.Id, (soup.Id, true), (pasta.Id, false));
        var studentId = await student.AccountIdAsync();

        var (page, _) = await _factory.ReadAsync(db => new EfStudentOrdersReader(db).GetAsync(studentId, null, null, 0, 10));

        var row = page.Orders.Should().ContainSingle().Subject;
        (row.Id, row.MenuDate, row.PickupStart, row.PickupEnd, row.Status, row.Payment)
            .Should().Be((order.Id, Monday, new TimeOnly(12, 0), new TimeOnly(12, 15), OrderStatus.PickedUp, OrderPayment.AtCounter));
        row.Lines.Should().BeEquivalentTo(
        [
            new StudentOrderLineRow(soup.Id, "Tomato soup", 2, true, 10m),
            new StudentOrderLineRow(pasta.Id, "Pasta", 1, false, 12.5m),
            new StudentOrderLineRow(cake.Id, "Cake", 1, null, 10m),
        ]);
    }

    [Fact]
    public async Task Given_ACancelledOrder_When_Reading_Then_ItIsListedAsCancelled()
    {
        var soup = await _manager.CreateMenuItemAsync("Tomato soup");
        await _manager.PublishMenuAsync(Monday, soup.Id);
        var student = await _factory.CreateStudentAsync();
        var order = await student.PlaceOrderAsync(Monday, soup.Id);
        await student.CancelOrderAsync(order.Id);
        var studentId = await student.AccountIdAsync();

        var (page, _) = await _factory.ReadAsync(db => new EfStudentOrdersReader(db).GetAsync(studentId, null, null, 0, 10));

        page.Orders.Should().ContainSingle().Which.Status.Should().Be(OrderStatus.Cancelled);
        page.TotalCount.Should().Be(1);
    }

    public async Task InitializeAsync() => _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose() => _factory.Dispose();
}
