using CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;
using CampusCanteen.Api.Features.DailyMenus.Shared;
using CampusCanteen.Api.Features.DailyMenus.UpdateDailyMenu;
using CampusCanteen.Api.Features.Notifications.GetMyNotifications;
using CampusCanteen.Api.Features.Waitlists.GetMyWaitlist;
using CampusCanteen.Api.Features.Waitlists.JoinWaitlist;
using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.IntegrationTests.Features.Waitlists;

/// <summary>Routes 58 to 60 over HTTP (R41, D70): wait for a sold-out dish, and be told when a cancel brings it back.</summary>
[Trait("Rule", "R41")]
public sealed class WaitlistEndpointTests : IAsyncLifetime, IDisposable
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    private readonly CanteenApiFactory _factory = new();
    private HttpClient _manager = null!;
    private HttpClient _first = null!;
    private HttpClient _waiting = null!;
    private Guid _soup;
    private Guid _menuId;

    [Fact]
    public async Task Given_ASoldOutDish_When_Joining_Then_Returns204AndStoresTheEntry()
    {
        await _first.PlaceOrderAsync(Monday, _soup);

        var response = await _waiting.PutAsJsonAsync(ApiClientExtensions.MyWaitlist, new JoinWaitlistRequest(Monday, _soup));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var mine = await _waiting.GetFromJsonAsync<GetMyWaitlistResponse>($"{ApiClientExtensions.MyWaitlist}?date=2026-11-02");
        mine!.MenuItemIds.Should().Equal(_soup);
        var student = await _waiting.AccountIdAsync();
        (await _factory.InDatabaseAsync(db => db.WaitlistEntries.AsNoTracking().CountAsync(e => e.StudentId == student && e.MenuItemId == _soup)))
            .Should().Be(1);
    }

    [Fact]
    public async Task Given_ADishWithPortionsLeft_When_Joining_Then_Returns409AndStoresNothing()
    {
        var response = await _waiting.PutAsJsonAsync(ApiClientExtensions.MyWaitlist, new JoinWaitlistRequest(Monday, _soup));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.ReadProblemCodeAsync()).Should().Be("Waitlist.NotSoldOut");
        (await _factory.InDatabaseAsync(db => db.WaitlistEntries.CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_NoDish_When_Joining_Then_Returns400()
    {
        var response = await _waiting.PutAsJsonAsync(ApiClientExtensions.MyWaitlist, new JoinWaitlistRequest(Monday, null));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Waitlist.MenuItemRequired");
    }

    [Fact]
    public async Task Given_Waiting_When_Leaving_Then_Returns204AndRemovesTheEntry()
    {
        await _first.PlaceOrderAsync(Monday, _soup);
        await _waiting.PutAsJsonAsync(ApiClientExtensions.MyWaitlist, new JoinWaitlistRequest(Monday, _soup));

        var response = await _waiting.DeleteAsync($"{ApiClientExtensions.MyWaitlist}?date=2026-11-02&menuItemId={_soup}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _factory.InDatabaseAsync(db => db.WaitlistEntries.CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_NoDate_When_ReadingTheWaitlist_Then_Returns400()
    {
        var response = await _waiting.GetAsync(ApiClientExtensions.MyWaitlist);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Waitlist.MenuDateRequired");
    }

    [Fact]
    [Trait("Rule", "R39")]
    public async Task Given_SomeoneWaiting_When_TheLastPortionIsCancelled_Then_TheyAreToldAndLeaveTheList()
    {
        var order = await _first.PlaceOrderAsync(Monday, _soup);
        await _waiting.PutAsJsonAsync(ApiClientExtensions.MyWaitlist, new JoinWaitlistRequest(Monday, _soup));

        var cancelled = await _first.CancelOrderAsync(order.Id);

        cancelled.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var notifications = await _waiting.GetFromJsonAsync<GetMyNotificationsResponse>(ApiClientExtensions.MyNotifications);
        notifications!.UnreadCount.Should().Be(1);
        notifications.Items.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            Kind = "DishBack",
            IsRead = false,
            MenuDate = (DateOnly?)Monday,
            MenuItemId = (Guid?)_soup,
            DishName = "Ciorbă",
        });
        (await _factory.InDatabaseAsync(db => db.WaitlistEntries.CountAsync())).Should().Be(0);
        var first = await _first.GetFromJsonAsync<GetMyNotificationsResponse>(ApiClientExtensions.MyNotifications);
        first!.Items.Should().BeEmpty();
    }

    [Fact]
    [Trait("Rule", "R39")]
    public async Task Given_SomeoneWaiting_When_TheManagerAddsPortions_Then_TheyAreTold()
    {
        await _first.PlaceOrderAsync(Monday, _soup);
        await _waiting.PutAsJsonAsync(ApiClientExtensions.MyWaitlist, new JoinWaitlistRequest(Monday, _soup));

        var updated = await _manager.PutAsJsonAsync(
            $"{ApiClientExtensions.DailyMenus}/{_menuId}",
            new UpdateDailyMenuRequest([new MenuEntryRequest(_soup, 5)], [ApiClientExtensions.Noon()]));

        updated.StatusCode.Should().Be(HttpStatusCode.OK);
        var notifications = await _waiting.GetFromJsonAsync<GetMyNotificationsResponse>(ApiClientExtensions.MyNotifications);
        notifications!.Items.Should().ContainSingle().Which.Kind.Should().Be("DishBack");
    }

    [Fact]
    [Trait("Rule", "R37")]
    public async Task Given_AStudentWaiting_When_TheyDeleteTheirAccount_Then_TheirEntriesGoWithIt()
    {
        await _first.PlaceOrderAsync(Monday, _soup);
        await _waiting.PutAsJsonAsync(ApiClientExtensions.MyWaitlist, new JoinWaitlistRequest(Monday, _soup));

        var response = await _waiting.SendAsync(new HttpRequestMessage(HttpMethod.Delete, ApiClientExtensions.MeRoot)
        {
            Content = JsonContent.Create(new { password = CanteenApiFactoryBase.TestPassword }),
        });

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _factory.InDatabaseAsync(db => db.WaitlistEntries.CountAsync())).Should().Be(0);
    }

    public async Task InitializeAsync()
    {
        _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);
        _first = await _factory.CreateStudentAsync();
        _waiting = await _factory.CreateStudentAsync();
        _soup = (await _manager.CreateMenuItemAsync("Ciorbă")).Id;

        // One portion: the first student's order sells it out.
        var menu = await _manager.PostAsJsonAsync(
            ApiClientExtensions.DailyMenus,
            new PublishDailyMenuRequest(Monday, [new MenuEntryRequest(_soup, 1)], [ApiClientExtensions.Noon()]));
        _menuId = (await menu.Content.ReadFromJsonAsync<PublishDailyMenuResponse>())!.Id;
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose() => _factory.Dispose();
}
