using System.Text.Json;

using CampusCanteen.Api.Features.Accounts.CreateStaffAccount;
using CampusCanteen.Api.Features.Accounts.DeleteMyAccount;
using CampusCanteen.Api.Features.Accounts.ResetStaffPassword;
using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Api.Features.Accounts.UpdateStaffAccount;
using CampusCanteen.Api.Features.Accounts.UpdateStudentAccount;
using CampusCanteen.Api.Features.Audit.GetAuditLog;
using CampusCanteen.Api.Features.DailyMenus.UpdateDailyMenu;
using CampusCanteen.Api.Features.MenuItems.CreateMenuItem;
using CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;
using CampusCanteen.Api.Features.Wallets.PayOutWallet;
using CampusCanteen.Api.Features.Wallets.TopUpWallet;
using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.IntegrationTests.Features.Audit.GetAuditLog;

/// <summary>
/// The audit log for the administrator (route 67, R45): staff actions arranged through the API on Mon 2 Nov, a minute
/// apart, then read back newest first.
/// </summary>
[Trait("Rule", "R45")]
public sealed class GetAuditLogEndpointTests : IAsyncLifetime, IDisposable
{
    private static readonly DateOnly Monday = new(2026, 11, 2);
    private static readonly DateOnly Tuesday = new(2026, 11, 3);

    private readonly CanteenApiFactory _factory = new();
    private HttpClient _administrator = null!;
    private HttpClient _manager = null!;
    private HttpClient _counter = null!;

    public async Task InitializeAsync()
    {
        _administrator = await _factory.CreateClientAsAsync(AccountRole.Administrator);
        _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);
        _counter = await _factory.CreateClientAsAsync(AccountRole.CounterStaff);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Given_EveryKindOfStaffAction_When_Reading_Then_Returns200WithEachNewestFirstAndChangesNothing()
    {
        await DoEveryActionAsync();
        var stored = await _factory.InDatabaseAsync(db => db.AuditEntries.CountAsync());

        var response = await _administrator.GetAsync(ApiClientExtensions.AuditLog(Monday, Monday));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var log = (await response.Content.ReadFromJsonAsync<GetAuditLogResponse>())!;
        log.Entries.Select(entry => entry.Action).Should().Equal(
            "WalletPaidOut", "WalletToppedUp", "StudentReactivated", "StudentDeactivated", "StaffPasswordReset", "StaffChanged",
            "StaffCreated", "DishDeleted", "MenuDeleted", "MenuChanged", "MenuPublished", "DishReactivated", "DishDeactivated",
            "DishChanged", "DishCreated");
        log.TotalCount.Should().Be(15);
        stored.Should().Be(15);
        (await _factory.InDatabaseAsync(db => db.AuditEntries.CountAsync())).Should().Be(15);
    }

    [Fact]
    public async Task Given_APriceChange_When_Reading_Then_NamesTheManagerTheDishAndBothPrices()
    {
        var dish = await _manager.CreateMenuItemAsync("Tomato soup", 10m);
        await _manager.PutAsJsonAsync($"{ApiClientExtensions.MenuItems}/{dish.Id}", new UpdateMenuItemRequest("Tomato soup", "Soup", 12.5m, null));
        var managerId = await _manager.AccountIdAsync();

        var log = await ReadAsync();

        var change = log.Entries[0];
        change.Action.Should().Be("DishChanged");
        change.Actor.Id.Should().Be(managerId);
        change.Actor.Name.Should().Be("Manager (SYNTHETIC)");
        change.Target.Id.Should().Be(dish.Id);
        change.Target.Label.Should().Be("Tomato soup");
        change.Amount.Should().Be(12.5m);
        change.PreviousAmount.Should().Be(10m);
        (await _factory.InDatabaseAsync(db => db.AuditEntries.CountAsync())).Should().Be(log.TotalCount);
    }

    [Fact]
    public async Task Given_AStudentToppedUpWhoDeletedTheirAccount_When_Reading_Then_TheEntryStaysWithNoEmail()
    {
        var student = await _factory.CreateStudentAsync();
        var me = (await student.GetFromJsonAsync<AccountResponse>(ApiClientExtensions.Me))!;
        await _counter.PostAsJsonAsync(ApiClientExtensions.TopUps, new TopUpWalletRequest(me.Email, 5m));
        _factory.Clock.Advance(TimeSpan.FromMinutes(1));
        await _counter.PostAsJsonAsync(ApiClientExtensions.Payouts, new PayOutWalletRequest(me.Email));
        var before = await ReadAsync();
        (await student.SendAsync(new HttpRequestMessage(HttpMethod.Delete, ApiClientExtensions.MeRoot)
        {
            Content = JsonContent.Create(new DeleteMyAccountRequest(CanteenApiFactoryBase.TestPassword)),
        })).StatusCode.Should().Be(HttpStatusCode.NoContent);

        var after = await ReadAsync();

        before.Entries.Select(entry => entry.Target.Email).Should().Equal(me.Email, me.Email);
        after.Entries.Select(entry => entry.Target.Id).Should().Equal(me.Id, me.Id);
        after.Entries.Select(entry => entry.Target.Email).Should().Equal(null, null);
        after.Entries.Select(entry => entry.Amount).Should().Equal(5m, 5m);
        (await _factory.InDatabaseAsync(db => db.AuditEntries.CountAsync(entry => entry.TargetId == me.Id))).Should().Be(2);
    }

    [Fact]
    public async Task Given_ThreeEntriesAndPagesOfTwo_When_ReadingPageTwo_Then_ReturnsTheOldest()
    {
        using var factory = new CanteenApiFactory(("Canteen:AuditLogPageSize", "2"));
        var manager = await factory.CreateClientAsAsync(AccountRole.Manager);
        var administrator = await factory.CreateClientAsAsync(AccountRole.Administrator);
        var first = await manager.CreateMenuItemAsync("Tomato soup");
        factory.Clock.Advance(TimeSpan.FromMinutes(1));
        await manager.CreateMenuItemAsync("Lentil soup");
        factory.Clock.Advance(TimeSpan.FromMinutes(1));
        await manager.CreateMenuItemAsync("Apple pie");

        var log = (await administrator.GetFromJsonAsync<GetAuditLogResponse>(ApiClientExtensions.AuditLog(Monday, Monday, page: 2)))!;

        log.Entries.Should().ContainSingle().Which.Target.Id.Should().Be(first.Id);
        log.Page.Should().Be(2);
        log.PageSize.Should().Be(2);
        log.TotalCount.Should().Be(3);
        (await factory.InDatabaseAsync(db => db.AuditEntries.CountAsync())).Should().Be(3);
    }

    [Fact]
    public async Task Given_ARefusedAction_When_Reading_Then_OnlyTheDoneOneIsThere()
    {
        await _manager.CreateMenuItemAsync("Tomato soup");

        var refused = await _manager.PostAsJsonAsync(ApiClientExtensions.MenuItems, new CreateMenuItemRequest("tomato soup", "Soup", 10m));

        refused.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ReadAsync()).Entries.Should().ContainSingle().Which.Action.Should().Be("DishCreated");
        (await _factory.InDatabaseAsync(db => db.AuditEntries.CountAsync())).Should().Be(1);
    }

    [Fact]
    public async Task Given_AnActionOnMonday_When_ReadingTuesday_Then_Returns200WithNoEntries()
    {
        await _manager.CreateMenuItemAsync("Tomato soup");

        var log = (await _administrator.GetFromJsonAsync<GetAuditLogResponse>(ApiClientExtensions.AuditLog(Tuesday, Tuesday)))!;

        log.Entries.Should().BeEmpty();
        log.TotalCount.Should().Be(0);
        (await _factory.InDatabaseAsync(db => db.AuditEntries.CountAsync())).Should().Be(1);
    }

    [Fact]
    public async Task Given_AStaffChange_When_ReadingTheRawJson_Then_ItsNamesAndNullsAreTheContract()
    {
        var created = await _administrator.PostAsJsonAsync(
            ApiClientExtensions.Staff, new CreateStaffAccountRequest("cook@canteen.example", "Ion Cook", "first-password", "CounterStaff"));
        var cook = (await created.Content.ReadFromJsonAsync<StaffAccountResponse>())!;

        var json = JsonElement.Parse(await _administrator.GetStringAsync(ApiClientExtensions.AuditLog(Monday, Monday)));

        json.EnumerateObject().Select(property => property.Name).Should().Equal("from", "to", "entries", "page", "pageSize", "totalCount");
        json.GetProperty("from").GetString().Should().Be("2026-11-02");
        var entry = json.GetProperty("entries")[0];
        entry.EnumerateObject().Select(property => property.Name).Should().Equal(
            "id", "atUtc", "actor", "action", "target", "amount", "previousAmount", "role", "isActive");
        entry.GetProperty("actor").EnumerateObject().Select(property => property.Name).Should().Equal("id", "name", "email");
        entry.GetProperty("target").EnumerateObject().Select(property => property.Name).Should().Equal("id", "label", "email");
        entry.GetProperty("atUtc").GetString().Should().Be("2026-11-02T07:30:00Z");
        entry.GetProperty("action").GetString().Should().Be("StaffCreated");
        entry.GetProperty("target").GetProperty("id").GetGuid().Should().Be(cook.Id);
        entry.GetProperty("target").GetProperty("label").ValueKind.Should().Be(JsonValueKind.Null);
        entry.GetProperty("target").GetProperty("email").GetString().Should().Be("cook@canteen.example");
        entry.GetProperty("amount").ValueKind.Should().Be(JsonValueKind.Null);
        entry.GetProperty("role").GetString().Should().Be("CounterStaff");
        entry.GetProperty("isActive").GetBoolean().Should().BeTrue();
    }

    [Fact]
    public async Task Given_ATopUp_When_ReadingTheRawJson_Then_TheAmountIsANumber()
    {
        var student = await _factory.AddAccountAsync("ana.pop@info.uaic.ro", AccountRole.Student);
        await _counter.PostAsJsonAsync(ApiClientExtensions.TopUps, new TopUpWalletRequest(student.Email, 12.5m));

        var json = JsonElement.Parse(await _administrator.GetStringAsync(ApiClientExtensions.AuditLog(Monday, Monday)));

        json.GetProperty("entries")[0].GetProperty("amount").GetDecimal().Should().Be(12.5m);
    }

    [Theory]
    [InlineData("?from=2026-11-02")]
    [InlineData("?to=2026-11-02")]
    [InlineData("?from=2026-11-03&to=2026-11-02")]
    [InlineData("?from=2026-01-01&to=2027-01-02")]
    public async Task Given_AMissingReversedOrTooLongPeriod_When_Reading_Then_Returns400InvalidPeriod(string queryString)
    {
        var response = await _administrator.GetAsync($"/api/v1/audit{queryString}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Audit.InvalidPeriod");
        (await _factory.InDatabaseAsync(db => db.AuditEntries.CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_PageZero_When_Reading_Then_Returns400InvalidPage()
    {
        var response = await _administrator.GetAsync(ApiClientExtensions.AuditLog(Monday, Monday, page: 0));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Audit.InvalidPage");
        (await _factory.InDatabaseAsync(db => db.AuditEntries.CountAsync())).Should().Be(0);
    }

    public void Dispose() => _factory.Dispose();

    private async Task<GetAuditLogResponse> ReadAsync() =>
        (await _administrator.GetFromJsonAsync<GetAuditLogResponse>(ApiClientExtensions.AuditLog(Monday, Monday)))!;

    /// <summary>The fifteen actions, one each, a minute apart: every handler that records, through its own route.</summary>
    private async Task DoEveryActionAsync()
    {
        var student = await _factory.AddAccountAsync("ana.pop@info.uaic.ro", AccountRole.Student);
        var dish = await _manager.CreateMenuItemAsync("Tomato soup", 10m);
        var dishUrl = $"{ApiClientExtensions.MenuItems}/{dish.Id}";
        await StepAsync(_manager.PutAsJsonAsync(dishUrl, new UpdateMenuItemRequest("Tomato soup", "Soup", 12m, null)));
        await StepAsync(_manager.PutAsJsonAsync(dishUrl, new UpdateMenuItemRequest("Tomato soup", "Soup", 12m, false)));
        await StepAsync(_manager.PutAsJsonAsync(dishUrl, new UpdateMenuItemRequest("Tomato soup", "Soup", 12m, true)));
        var publish = ApiClientExtensions.PublishRequest(Tuesday, dish.Id);
        var menu = await _manager.PublishMenuAsync(Tuesday, dish.Id);
        var menuUrl = $"{ApiClientExtensions.DailyMenus}/{menu.Id}";
        await StepAsync(_manager.PutAsJsonAsync(menuUrl, new UpdateDailyMenuRequest(publish.Entries, publish.Slots)));
        await StepAsync(_manager.DeleteAsync(menuUrl));
        await StepAsync(_manager.DeleteAsync(dishUrl));
        var created = await _administrator.PostAsJsonAsync(
            ApiClientExtensions.Staff, new CreateStaffAccountRequest("cook@canteen.example", "Ion Cook", "first-password", "CounterStaff"));
        var cook = (await created.Content.ReadFromJsonAsync<StaffAccountResponse>())!;
        await StepAsync(_administrator.PutAsJsonAsync(ApiClientExtensions.StaffAccount(cook.Id), new UpdateStaffAccountRequest("Manager", null)));
        await StepAsync(_administrator.PutAsJsonAsync(ApiClientExtensions.StaffPassword(cook.Id), new ResetStaffPasswordRequest("a-new-password")));
        await StepAsync(_administrator.PutAsJsonAsync(ApiClientExtensions.StudentAccount(student.Id), new UpdateStudentAccountRequest(false)));
        await StepAsync(_administrator.PutAsJsonAsync(ApiClientExtensions.StudentAccount(student.Id), new UpdateStudentAccountRequest(true)));
        await StepAsync(_counter.PostAsJsonAsync(ApiClientExtensions.TopUps, new TopUpWalletRequest(student.Email, 20m)));
        await StepAsync(_counter.PostAsJsonAsync(ApiClientExtensions.Payouts, new PayOutWalletRequest(student.Email)));
    }

    private async Task StepAsync(Task<HttpResponseMessage> request)
    {
        _factory.Clock.Advance(TimeSpan.FromMinutes(1));
        (await request).EnsureSuccessStatusCode();
    }
}
