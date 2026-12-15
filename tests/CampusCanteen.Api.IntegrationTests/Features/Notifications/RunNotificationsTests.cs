using CampusCanteen.Api.Common.Cqrs;
using CampusCanteen.Api.Features.Accounts.UpdateMyProfile;
using CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;
using CampusCanteen.Api.Features.DailyMenus.Shared;
using CampusCanteen.Api.Features.Notifications.RunNotifications;
using CampusCanteen.Api.Features.Waitlists.JoinWaitlist;
using CampusCanteen.Domain.Notifications;

using Microsoft.Extensions.DependencyInjection;

namespace CampusCanteen.Api.IntegrationTests.Features.Notifications;

/// <summary>
/// The background service's run (D70) on the real host: its handler resolved from the app's services, the real
/// repositories, and the emails written by the pickup folder's adapter. The dispatcher itself is off in tests.
/// </summary>
public sealed class RunNotificationsTests : IAsyncLifetime, IDisposable
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    private readonly CanteenApiFactory _factory = new();
    private HttpClient _manager = null!;
    private HttpClient _student = null!;
    private Guid _soup;

    [Fact]
    [Trait("Rule", "R40")]
    public async Task Given_AStudentWhoChoseDishBack_When_TheDishComesBackAndARunFollows_Then_TheEmailIsSentAndMarked()
    {
        await _student.PutAsJsonAsync(ApiClientExtensions.MyProfile, new UpdateMyProfileRequest(null, null, null, ["DishBack"]));
        var first = await _factory.CreateStudentAsync();
        var order = await first.PlaceOrderAsync(Monday, _soup);
        await _student.PutAsJsonAsync(ApiClientExtensions.MyWaitlist, new JoinWaitlistRequest(Monday, _soup));
        await first.CancelOrderAsync(order.Id);

        var outcome = await RunAsync();

        outcome.Should().Be(new RunNotificationsOutcome(0, 1, 0, 0));
        (await _factory.InDatabaseAsync(db => db.Notifications.AsNoTracking().SingleAsync())).EmailState.Should().Be(NotificationEmailState.Sent);
        MailText().Should().Contain("Soup is back for Monday 2 November 2026");
    }

    [Fact]
    [Trait("Rule", "R40")]
    public async Task Given_AStudentWhoChoseNothing_When_ARunFollows_Then_NoEmailAndTheNotificationStays()
    {
        var first = await _factory.CreateStudentAsync();
        var order = await first.PlaceOrderAsync(Monday, _soup);
        await _student.PutAsJsonAsync(ApiClientExtensions.MyWaitlist, new JoinWaitlistRequest(Monday, _soup));
        await first.CancelOrderAsync(order.Id);
        var mailsBefore = MailCount();

        var outcome = await RunAsync();

        outcome.NotWanted.Should().Be(1);
        MailCount().Should().Be(mailsBefore);
        (await _factory.InDatabaseAsync(db => db.Notifications.AsNoTracking().SingleAsync())).EmailState.Should().Be(NotificationEmailState.NotWanted);
    }

    [Fact]
    [Trait("Rule", "R42")]
    public async Task Given_ASavedCartAndNoOrder_When_ARunIsWithinTheLead_Then_TheStudentIsRemindedOnce()
    {
        await _student.SaveCartAsync(Monday, null, (_soup, 1));
        await _student.PutAsJsonAsync(ApiClientExtensions.MyProfile, new UpdateMyProfileRequest(null, null, null, ["CutoffReminder"]));
        _factory.Clock.Advance(TimeSpan.FromMinutes(5));

        var first = await RunAsync();
        var second = await RunAsync();

        first.Should().Be(new RunNotificationsOutcome(1, 1, 0, 0));
        second.Should().Be(RunNotificationsOutcome.Nothing);
        var reminder = await _factory.InDatabaseAsync(db => db.Notifications.AsNoTracking().SingleAsync());
        reminder.Should().BeEquivalentTo(new { Kind = NotificationKind.CutoffReminder, MenuDate = (DateOnly?)Monday, EmailState = NotificationEmailState.Sent });
        MailText().Should().Contain("Orders close at 10:00");
    }

    [Fact]
    [Trait("Rule", "R42")]
    public async Task Given_ACartAlreadyOrdered_When_ARunIsWithinTheLead_Then_NobodyIsReminded()
    {
        await _student.SaveCartAsync(Monday, null, (_soup, 1));
        await _student.PlaceOrderAsync(Monday, _soup);

        var outcome = await RunAsync();

        outcome.Reminded.Should().Be(0);
        (await _factory.InDatabaseAsync(db => db.Notifications.CountAsync())).Should().Be(0);
    }

    public async Task InitializeAsync()
    {
        _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);
        _student = await _factory.CreateStudentAsync();
        _soup = (await _manager.CreateMenuItemAsync("Soup")).Id;
        (await _manager.PostAsJsonAsync(
            ApiClientExtensions.DailyMenus,
            new PublishDailyMenuRequest(Monday, [new MenuEntryRequest(_soup, 1)], [ApiClientExtensions.Noon()]))).EnsureSuccessStatusCode();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose() => _factory.Dispose();

    /// <summary>One run of the background service, as the dispatcher makes it: its own scope.</summary>
    private async Task<RunNotificationsOutcome> RunAsync()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<RunNotificationsCommand, RunNotificationsOutcome>>();
        return (await handler.HandleAsync(new RunNotificationsCommand(), CancellationToken.None)).Value;
    }

    private int MailCount() => Directory.Exists(_factory.MailDirectory) ? Directory.GetFiles(_factory.MailDirectory).Length : 0;

    private string MailText() => string.Join('\n', Directory.GetFiles(_factory.MailDirectory).Select(File.ReadAllText));
}
