using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Api.Features.Accounts.UpdateMyProfile;
using CampusCanteen.Api.Features.Notifications.GetMyNotifications;
using CampusCanteen.Api.Features.Notifications.MarkNotificationsRead;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Notifications;

namespace CampusCanteen.Api.IntegrationTests.Features.Notifications;

/// <summary>Routes 56 and 57 over HTTP (R39, D70), the no-show's notification and its undo, and R40's email choices.</summary>
[Trait("Rule", "R39")]
public sealed class NotificationsEndpointTests : IAsyncLifetime, IDisposable
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    /// <summary>From Monday 09:30 to 12:16, one minute after the 12:00–12:15 window ended.</summary>
    private static readonly TimeSpan PastTheWindow = new(2, 46, 0);

    private readonly CanteenApiFactory _factory = new();
    private HttpClient _manager = null!;
    private HttpClient _counter = null!;
    private HttpClient _student = null!;
    private Guid _soup;

    [Fact]
    public async Task Given_ANoShow_When_Reading_Then_Returns200WithTheNotificationAndTheUnreadCount()
    {
        var order = await NoShowAsync();

        var response = await _student.GetAsync(ApiClientExtensions.MyNotifications);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetMyNotificationsResponse>();
        body.Should().BeEquivalentTo(new { Page = 1, PageSize = 20, TotalCount = 1, UnreadCount = 1 });
        body!.Items.Should().ContainSingle().Which.Should().BeEquivalentTo(new
        {
            Kind = "NoShowRecorded",
            OrderId = (Guid?)order,
            MenuDate = (DateOnly?)Monday,
            Amount = (decimal?)null,
            IsRead = false,
        });
        (await _factory.InDatabaseAsync(db => db.Notifications.AsNoTracking().CountAsync(n => n.Kind == NotificationKind.NoShowRecorded)))
            .Should().Be(1);
    }

    [Fact]
    public async Task Given_AnUnreadNotification_When_MarkingAllRead_Then_Returns204AndTheCountIsZero()
    {
        await NoShowAsync();

        var response = await _student.PostAsJsonAsync(ApiClientExtensions.MyNotificationsRead, new MarkNotificationsReadRequest(null, true));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var body = await _student.GetFromJsonAsync<GetMyNotificationsResponse>(ApiClientExtensions.MyNotifications);
        body!.UnreadCount.Should().Be(0);
        (await _factory.InDatabaseAsync(db => db.Notifications.AsNoTracking().SingleAsync())).ReadAtUtc
            .Should().Be(_factory.Clock.GetUtcNow().UtcDateTime);
    }

    [Fact]
    public async Task Given_AnotherStudentsId_When_MarkingRead_Then_Returns204AndLeavesItUnread()
    {
        await NoShowAsync();
        var id = (await _student.GetFromJsonAsync<GetMyNotificationsResponse>(ApiClientExtensions.MyNotifications))!.Items[0].Id;
        var someoneElse = await _factory.CreateStudentAsync();

        var response = await someoneElse.PostAsJsonAsync(ApiClientExtensions.MyNotificationsRead, new MarkNotificationsReadRequest([id], null));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _factory.InDatabaseAsync(db => db.Notifications.AsNoTracking().SingleAsync())).ReadAtUtc.Should().BeNull();
    }

    [Fact]
    public async Task Given_NeitherIdsNorAll_When_MarkingRead_Then_Returns400()
    {
        var response = await _student.PostAsJsonAsync(ApiClientExtensions.MyNotificationsRead, new MarkNotificationsReadRequest(null, null));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Notification.ReadTargetRequired");
    }

    [Fact]
    public async Task Given_PageZero_When_Reading_Then_Returns400()
    {
        var response = await _student.GetAsync($"{ApiClientExtensions.MyNotifications}?page=0");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Notification.InvalidPage");
    }

    [Fact]
    [Trait("Rule", "R27")]
    public async Task Given_ANoShowUndone_When_Reading_Then_ItsNotificationIsGone()
    {
        var order = await NoShowAsync();

        var undone = await _counter.UndoOrderMarkAsync(order);

        undone.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var body = await _student.GetFromJsonAsync<GetMyNotificationsResponse>(ApiClientExtensions.MyNotifications);
        body!.Items.Should().BeEmpty();
        (await _factory.InDatabaseAsync(db => db.Notifications.CountAsync())).Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R40")]
    public async Task Given_KindsByName_When_UpdatingTheProfile_Then_Returns200WithThemAndStoresThem()
    {
        var response = await _student.PutAsJsonAsync(
            ApiClientExtensions.MyProfile, new UpdateMyProfileRequest(null, null, null, ["cutoffReminder", "DishBack"]));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<ProfileResponse>())!.EmailNotifications.Should().Equal("DishBack", "CutoffReminder");
        var id = await _student.AccountIdAsync();
        (await _factory.InDatabaseAsync(db => db.Accounts.AsNoTracking().SingleAsync(a => a.Id == id))).EmailNotifications
            .Should().Be(NotificationKind.DishBack | NotificationKind.CutoffReminder);
    }

    [Fact]
    [Trait("Rule", "R40")]
    public async Task Given_AnUnknownKind_When_UpdatingTheProfile_Then_Returns400AndKeepsTheChoice()
    {
        var response = await _student.PutAsJsonAsync(ApiClientExtensions.MyProfile, new UpdateMyProfileRequest(null, null, null, ["Newsletter"]));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Notification.UnknownKind");
        var id = await _student.AccountIdAsync();
        (await _factory.InDatabaseAsync(db => db.Accounts.AsNoTracking().SingleAsync(a => a.Id == id))).EmailNotifications
            .Should().Be(NotificationKind.None);
    }

    [Fact]
    [Trait("Rule", "R40")]
    public async Task Given_Staff_When_ChoosingAKind_Then_Returns400()
    {
        var response = await _manager.PutAsJsonAsync(ApiClientExtensions.MyProfile, new UpdateMyProfileRequest(null, null, null, ["DishBack"]));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Account.EmailNotificationsStudentsOnly");
    }

    [Fact]
    [Trait("Decision", "D68")]
    public async Task Given_ANotification_When_DownloadingMyData_Then_TheFileHoldsIt()
    {
        await NoShowAsync();

        var response = await _student.GetAsync(ApiClientExtensions.MyData);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = System.Text.Json.JsonElement.Parse(await response.Content.ReadAsByteArrayAsync());
        json.GetProperty("notifications")[0].GetProperty("kind").GetString().Should().Be("NoShowRecorded");
        json.GetProperty("waitlist").GetArrayLength().Should().Be(0);
        json.GetProperty("account").GetProperty("emailNotifications").GetArrayLength().Should().Be(0);
    }

    public async Task InitializeAsync()
    {
        _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);
        _counter = await _factory.CreateClientAsAsync(AccountRole.CounterStaff);
        _student = await _factory.CreateStudentAsync();
        _soup = (await _manager.CreateMenuItemAsync("Soup")).Id;
        await _manager.PublishMenuAsync(Monday, _soup);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose() => _factory.Dispose();

    /// <summary>The student's order, marked a no-show by the counter once its window has ended.</summary>
    private async Task<Guid> NoShowAsync()
    {
        var order = await _student.PlaceOrderAsync(Monday, _soup);
        _factory.Clock.Advance(PastTheWindow);
        (await _counter.MarkNoShowAsync(order.Id)).EnsureSuccessStatusCode();
        return order.Id;
    }
}
