using System.Diagnostics;

using CampusCanteen.Domain.Notifications;

namespace CampusCanteen.Api.IntegrationTests.Common.Notifications;

/// <summary>
/// The background service of D70 on its own: arranged with it off (the test host's default), then a host of the same
/// database switched on with a one-second tick sends the pending email without any request. A file database, since the
/// service and the test read it at the same time; the timer runs in real time (the test clock sets only the time of
/// day), so the test waits for it.
/// </summary>
public sealed class NotificationDispatcherTests : IDisposable
{
    private readonly ParallelCanteenApiFactory _factory = ParallelCanteenApiFactory.OnTemporaryFile();

    [Fact]
    [Trait("Rule", "R40")]
    public async Task Given_APendingEmailAStudentWants_When_TheServiceRuns_Then_ItIsSentWithoutARequest()
    {
        var student = await _factory.AddAccountAsync("ana@info.uaic.ro", AccountRole.Student);
        await _factory.InDatabaseAsync(async db =>
        {
            var account = await db.Accounts.SingleAsync(a => a.Id == student.Id);
            account.ChangeProfile(new ProfileChange(null, null, null, NotificationKind.TopUpCredited));
            db.Notifications.Add(Notification.TopUpCredited(student.Id, 50m, _factory.Clock.GetUtcNow().UtcDateTime));
            return await db.SaveChangesAsync();
        });

        await using var running = _factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Notifications:DispatcherEnabled", "true");
            builder.UseSetting("Notifications:TickSeconds", "1");
        });
        _ = running.Services;
        var state = await StateWithinAsync(TimeSpan.FromSeconds(15));

        state.Should().Be(NotificationEmailState.Sent);
        Directory.GetFiles(_factory.MailDirectory).Should().ContainSingle();
    }

    public void Dispose() => _factory.Dispose();

    /// <summary>The email's state once it is no longer pending, or still pending when the time is up.</summary>
    private async Task<NotificationEmailState> StateWithinAsync(TimeSpan limit)
    {
        var waited = Stopwatch.StartNew();
        var state = NotificationEmailState.Pending;
        while (state == NotificationEmailState.Pending && waited.Elapsed < limit)
        {
            await Task.Delay(200);
            state = await _factory.InDatabaseAsync(db => db.Notifications.AsNoTracking().Select(n => n.EmailState).SingleAsync());
        }

        return state;
    }
}
