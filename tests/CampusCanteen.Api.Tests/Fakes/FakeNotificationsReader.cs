using CampusCanteen.Domain.Notifications;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>
/// <see cref="INotificationsReader"/> that returns the page a test gives it (empty by default), and records what it was
/// asked for in <see cref="LastRequest"/>.
/// </summary>
public sealed class FakeNotificationsReader(NotificationsPage? page = null) : INotificationsReader
{
    public (Guid AccountId, int Skip, int Take)? LastRequest { get; private set; }

    public Task<NotificationsPage> GetAsync(Guid accountId, int skip, int take, CancellationToken cancellationToken = default)
    {
        LastRequest = (accountId, skip, take);
        return Task.FromResult(page ?? new NotificationsPage([], 0, 0));
    }
}
