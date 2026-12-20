using System.Text.Json;

using CampusCanteen.Api.Features.Accounts.GetMyData;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Carts;
using CampusCanteen.Domain.Favourites;
using CampusCanteen.Domain.MenuItems;
using CampusCanteen.Domain.Orders;
using CampusCanteen.Domain.Wallets;

namespace CampusCanteen.Api.Tests.Features.Accounts.GetMyData;

public class GetMyDataHandlerTests
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    private readonly TestClock _clock = TestClock.MondayMorning();
    private readonly Account _student = AccountBuilder.With("ana@info.uaic.ro");
    private readonly Guid _soup = Guid.CreateVersion7();

    [Fact]
    [Trait("Decision", "D68")]
    public async Task Given_AStudentWithOrdersACartAndAWallet_When_Exporting_Then_TheFileHoldsAllOfItAndNoPasswordHash()
    {
        _student.ChangeProfile(new ProfileChange(null, "ro", Allergens.Milk));
        var orderId = Guid.CreateVersion7();
        var order = new StudentOrderRow(
            orderId, Monday, new TimeOnly(12, 0), new TimeOnly(12, 15), OrderStatus.PickedUp, _clock.GetUtcNow().UtcDateTime,
            [new StudentOrderLineRow(_soup, "Soup", 2, true, 9.50m)], OrderPayment.Wallet);
        var entry = new WalletHistoryRow(Guid.CreateVersion7(), WalletEntryKind.Charge, -19m, _clock.GetUtcNow().UtcDateTime, orderId, Monday, false);
        var cart = Cart.Create(_student.Id, Monday.AddDays(1), new TimeOnly(12, 0), [new CartLine(_soup, 1)], _clock.GetUtcNow().UtcDateTime).Value;
        var orders = new FakeStudentOrdersReader(new StudentOrdersPage([order], 1));
        var wallets = new FakeWalletHistoryReader(new WalletHistoryPage(31m, [entry], 1));
        var handler = new GetMyDataHandler(
            new FakeAccountRepository(_student), orders, new FakeCartRepository(cart), wallets, new FakeNotificationsReader(), new FakeWaitlistRepository(), new FakeFavouriteDishRepository(), new FakeAccountSessionRepository(), _clock.ToCanteenClock());

        var result = await handler.HandleAsync(new GetMyDataQuery(_student.Id), CancellationToken.None);

        result.Value.FileName.Should().Be("campuscanteen-my-data-2026-11-02.json");
        orders.LastCall.Should().Be((_student.Id, (DateOnly?)null, (DateOnly?)null, 0, int.MaxValue));
        wallets.LastRequest.Should().Be((_student.Id, 0, int.MaxValue));
        var json = JsonElement.Parse(result.Value.ToBytes());
        json.GetProperty("account").GetProperty("email").GetString().Should().Be("ana@info.uaic.ro");
        json.GetProperty("account").GetProperty("language").GetString().Should().Be("ro");
        json.GetProperty("account").GetProperty("hiddenAllergens")[0].GetString().Should().Be("Milk");
        json.GetProperty("orders")[0].GetProperty("status").GetString().Should().Be("PickedUp");
        json.GetProperty("orders")[0].GetProperty("payment").GetString().Should().Be("Wallet");
        json.GetProperty("orders")[0].GetProperty("total").GetDecimal().Should().Be(19m);
        json.GetProperty("orders")[0].GetProperty("lines")[0].GetProperty("liked").GetBoolean().Should().BeTrue();
        json.GetProperty("carts")[0].GetProperty("menuDate").GetString().Should().Be("2026-11-03");
        json.GetProperty("carts")[0].GetProperty("lines")[0].GetProperty("quantity").GetInt32().Should().Be(1);
        json.GetProperty("wallet").GetProperty("balance").GetDecimal().Should().Be(31m);
        json.GetProperty("wallet").GetProperty("entries")[0].GetProperty("kind").GetString().Should().Be("Charge");
        var text = System.Text.Encoding.UTF8.GetString(result.Value.ToBytes());
        text.Should().NotContain(_student.PasswordHash).And.NotContainEquivalentOf("passwordHash").And.NotContain(_student.SecurityStamp);
    }

    [Fact]
    [Trait("Decision", "D68")]
    public async Task Given_AStudentWithNothingYet_When_Exporting_Then_TheListsAreEmptyAndTheBalanceZero()
    {
        var handler = new GetMyDataHandler(
            new FakeAccountRepository(_student), new FakeStudentOrdersReader(), new FakeCartRepository(), new FakeWalletHistoryReader(), new FakeNotificationsReader(), new FakeWaitlistRepository(), new FakeFavouriteDishRepository(), new FakeAccountSessionRepository(), _clock.ToCanteenClock());

        var result = await handler.HandleAsync(new GetMyDataQuery(_student.Id), CancellationToken.None);

        result.Value.Data.Orders.Should().BeEmpty();
        result.Value.Data.Carts.Should().BeEmpty();
        result.Value.Data.Wallet.Balance.Should().Be(0m);
        result.Value.Data.Account.Language.Should().BeNull();
        result.Value.Data.ExportedAtUtc.Should().Be(_clock.GetUtcNow().UtcDateTime);
    }

    [Fact]
    [Trait("Rule", "R43")]
    public async Task Given_StarredDishes_When_Exporting_Then_TheFileHoldsEachDishAndWhenItWasStarred()
    {
        var now = _clock.GetUtcNow().UtcDateTime;
        var favourites = new FakeFavouriteDishRepository(FavouriteDish.Star(_student.Id, _soup, now).Value);
        var handler = new GetMyDataHandler(
            new FakeAccountRepository(_student), new FakeStudentOrdersReader(), new FakeCartRepository(), new FakeWalletHistoryReader(), new FakeNotificationsReader(), new FakeWaitlistRepository(), favourites, new FakeAccountSessionRepository(), _clock.ToCanteenClock());

        var result = await handler.HandleAsync(new GetMyDataQuery(_student.Id), CancellationToken.None);

        var favourite = JsonElement.Parse(result.Value.ToBytes()).GetProperty("favourites")[0];
        favourite.GetProperty("menuItemId").GetGuid().Should().Be(_soup);
        favourite.GetProperty("starredAtUtc").GetDateTime().Should().Be(now);
    }

    [Fact]
    [Trait("Rule", "R44")]
    public async Task Given_ASession_When_Exporting_Then_TheFileHoldsItsDeviceAndTimesOnly()
    {
        var now = _clock.GetUtcNow().UtcDateTime;
        var sessions = new FakeAccountSessionRepository(AccountSession.Start(_student.Id, "Edge · Windows", now).Value);
        var handler = new GetMyDataHandler(
            new FakeAccountRepository(_student), new FakeStudentOrdersReader(), new FakeCartRepository(), new FakeWalletHistoryReader(), new FakeNotificationsReader(), new FakeWaitlistRepository(), new FakeFavouriteDishRepository(), sessions, _clock.ToCanteenClock());

        var result = await handler.HandleAsync(new GetMyDataQuery(_student.Id), CancellationToken.None);

        var session = JsonElement.Parse(result.Value.ToBytes()).GetProperty("sessions")[0];
        session.EnumerateObject().Select(property => property.Name).Should().Equal("device", "signedInAtUtc", "lastSeenAtUtc");
        session.GetProperty("device").GetString().Should().Be("Edge · Windows");
        session.GetProperty("signedInAtUtc").GetDateTime().Should().Be(now);
    }

    [Fact]
    public async Task Given_AnAccountGoneSinceTheSessionCheck_When_Exporting_Then_ReturnsNotFound()
    {
        var handler = new GetMyDataHandler(
            new FakeAccountRepository(), new FakeStudentOrdersReader(), new FakeCartRepository(), new FakeWalletHistoryReader(), new FakeNotificationsReader(), new FakeWaitlistRepository(), new FakeFavouriteDishRepository(), new FakeAccountSessionRepository(), _clock.ToCanteenClock());

        var result = await handler.HandleAsync(new GetMyDataQuery(_student.Id), CancellationToken.None);

        result.Error.Code.Should().Be("Account.NotFound");
    }
}
