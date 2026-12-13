using CampusCanteen.Api.Features.Orders.PlaceOrder;
using CampusCanteen.Api.Features.Orders.UpdateOrder;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.Orders;
using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.IntegrationTests.Features.Orders;

/// <summary>
/// D66 over HTTP: a <c>Wallet</c> order is charged, changed, refunded and kept on a no-show, each in the database's
/// ledger; a low balance and an unknown method are refused with nothing stored; an order with no method is paid at the
/// counter and touches no wallet.
/// </summary>
[Trait("Decision", "D66")]
public sealed class OrderPaymentEndpointTests : IAsyncLifetime, IDisposable
{
    private static readonly DateOnly Today = new(2026, 11, 2);
    private static readonly TimeOnly Noon = new(12, 0);

    private readonly CanteenApiFactory _factory = new();
    private HttpClient _manager = null!;
    private HttpClient _student = null!;
    private HttpClient _counter = null!;
    private Guid _studentId;

    [Fact]
    public async Task Given_EnoughInTheWallet_When_PlacingAWalletOrder_Then_Returns201AndTheLedgerHasTheCharge()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup", 12.5m);
        await _manager.PublishMenuAsync(Today, soup.Id);
        await _factory.FundWalletAsync(_studentId, 30m);

        var response = await PlaceAsync(soup.Id, quantity: 2, payment: "Wallet");

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<PlaceOrderResponse>();
        body!.Payment.Should().Be("Wallet");
        body.Total.Should().Be(25m);
        body.Lines.Should().Equal(new PlaceOrderLineResponse(soup.Id, 2, 12.5m));
        (await _factory.BalanceAsync(_studentId)).Should().Be(5m);
        var stored = await _factory.InDatabaseAsync(db => db.Orders.AsNoTracking().Include(order => order.Lines).SingleAsync());
        stored.Payment.Should().Be(OrderPayment.Wallet);
        stored.Lines.Single().UnitPrice.Should().Be(12.5m);
        (await EntryAsync(WalletEntryKind.Charge)).OrderId.Should().Be(body.Id);
    }

    [Fact]
    public async Task Given_LessThanTheTotal_When_PlacingAWalletOrder_Then_Returns422AndStoresNothing()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, soup.Id);
        await _factory.FundWalletAsync(_studentId, 9.99m);

        var response = await PlaceAsync(soup.Id, payment: "Wallet");

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("Wallet.InsufficientFunds");
        (await _factory.BalanceAsync(_studentId)).Should().Be(9.99m);
        (await _factory.InDatabaseAsync(db => db.Orders.CountAsync())).Should().Be(0);
        (await _factory.InDatabaseAsync(db => db.Set<DailyMenuEntry>().Select(entry => entry.PortionsLeft).SingleAsync())).Should().Be(10);
    }

    [Fact]
    public async Task Given_NoWallet_When_PlacingAWalletOrder_Then_Returns422AndOpensNoWallet()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, soup.Id);

        var response = await PlaceAsync(soup.Id, payment: "Wallet");

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("Wallet.InsufficientFunds");
        (await _factory.InDatabaseAsync(db => db.Wallets.CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_AnUnknownMethod_When_PlacingOrder_Then_Returns400()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, soup.Id);

        var response = await PlaceAsync(soup.Id, payment: "Card");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Order.PaymentInvalid");
    }

    [Fact]
    public async Task Given_NoMethod_When_PlacingOrder_Then_IsPaidAtTheCounterWithItsPrice()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup", 7m);
        await _manager.PublishMenuAsync(Today, soup.Id);

        var order = await _student.PlaceOrderAsync(Today, soup.Id);

        order.Payment.Should().Be("AtCounter");
        order.Total.Should().Be(7m);
        (await _factory.InDatabaseAsync(db => db.Orders.SingleAsync())).Payment.Should().Be(OrderPayment.AtCounter);
        (await _factory.InDatabaseAsync(db => db.Wallets.CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_AWalletOrder_When_GrowingThenShrinkingIt_Then_TheLedgerChargesAndRefundsTheDifference()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, soup.Id);
        await _factory.FundWalletAsync(_studentId, 50m);
        var order = (await (await PlaceAsync(soup.Id, payment: "Wallet")).Content.ReadFromJsonAsync<PlaceOrderResponse>())!;

        var grown = await _student.UpdateOrderAsync(order.Id, Noon, (soup.Id, 2));
        var reply = await grown.Content.ReadFromJsonAsync<UpdateOrderResponse>();
        var balanceAfterGrowing = await _factory.BalanceAsync(_studentId);
        var shrunk = await _student.UpdateOrderAsync(order.Id, Noon, (soup.Id, 1));

        grown.StatusCode.Should().Be(HttpStatusCode.OK);
        reply!.Total.Should().Be(20m);
        balanceAfterGrowing.Should().Be(30m);
        (await shrunk.Content.ReadFromJsonAsync<UpdateOrderResponse>())!.Total.Should().Be(10m);
        (await _factory.BalanceAsync(_studentId)).Should().Be(40m);
        (await EntryAsync(WalletEntryKind.Refund)).Amount.Should().Be(10m);
    }

    [Fact]
    public async Task Given_TooLittleForTheExtra_When_GrowingAWalletOrder_Then_Returns422AndChangesNothing()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, soup.Id);
        await _factory.FundWalletAsync(_studentId, 15m);
        var order = (await (await PlaceAsync(soup.Id, payment: "Wallet")).Content.ReadFromJsonAsync<PlaceOrderResponse>())!;

        var response = await _student.UpdateOrderAsync(order.Id, Noon, (soup.Id, 2));

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("Wallet.InsufficientFunds");
        (await _factory.BalanceAsync(_studentId)).Should().Be(5m);
        (await _factory.InDatabaseAsync(db => db.Set<OrderLine>().SingleAsync())).Quantity.Should().Be(1);
        (await _factory.InDatabaseAsync(db => db.Set<DailyMenuEntry>().Select(entry => entry.PortionsLeft).SingleAsync())).Should().Be(9);
    }

    [Fact]
    public async Task Given_AWalletOrder_When_Cancelling_Then_TheWholeChargeComesBack()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, soup.Id);
        await _factory.FundWalletAsync(_studentId, 30m);
        var order = (await (await PlaceAsync(soup.Id, quantity: 2, payment: "Wallet")).Content.ReadFromJsonAsync<PlaceOrderResponse>())!;

        var response = await _student.CancelOrderAsync(order.Id);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _factory.BalanceAsync(_studentId)).Should().Be(30m);
        (await EntryAsync(WalletEntryKind.Refund)).Amount.Should().Be(20m);
    }

    [Fact]
    public async Task Given_AWalletOrder_When_MarkedNoShowAndUndone_Then_TheChargeIsKept()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup");
        await _manager.PublishMenuAsync(Today, soup.Id);
        await _factory.FundWalletAsync(_studentId, 30m);
        var order = (await (await PlaceAsync(soup.Id, payment: "Wallet")).Content.ReadFromJsonAsync<PlaceOrderResponse>())!;
        _factory.Clock.Advance(TimeSpan.FromHours(2).Add(TimeSpan.FromMinutes(46)));

        var noShow = await _counter.MarkNoShowAsync(order.Id);
        var balanceAfterNoShow = await _factory.BalanceAsync(_studentId);
        var undone = await _counter.UndoOrderMarkAsync(order.Id);

        noShow.StatusCode.Should().Be(HttpStatusCode.NoContent);
        undone.StatusCode.Should().Be(HttpStatusCode.NoContent);
        balanceAfterNoShow.Should().Be(20m);
        (await _factory.BalanceAsync(_studentId)).Should().Be(20m);
    }

    public async Task InitializeAsync()
    {
        _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);
        _student = await _factory.CreateClientAsAsync(AccountRole.Student);
        _counter = await _factory.CreateClientAsAsync(AccountRole.CounterStaff);
        _studentId = await _student.AccountIdAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose() => _factory.Dispose();

    private Task<HttpResponseMessage> PlaceAsync(Guid dishId, int quantity = 1, string? payment = null) =>
        _student.PostAsJsonAsync(
            ApiClientExtensions.Orders,
            new PlaceOrderRequest(Today, Noon, [new PlaceOrderLineRequest(dishId, quantity)], Payment: payment));

    /// <summary>The ledger's one entry of that kind (each test makes at most one).</summary>
    private Task<WalletEntry> EntryAsync(WalletEntryKind kind) =>
        _factory.InDatabaseAsync(db => db.Set<WalletEntry>().AsNoTracking().SingleAsync(entry => entry.Kind == kind));
}
