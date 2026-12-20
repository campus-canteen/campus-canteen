using CampusCanteen.Api.Features.Sessions.GetMySessions;
using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.Tests.Features.Sessions.GetMySessions;

public class GetMySessionsHandlerTests
{
    private static readonly Guid Ana = Guid.CreateVersion7();

    private readonly TestClock _clock = TestClock.MondayMorning();
    private readonly FakeAccountSessionRepository _sessions = new();

    private GetMySessionsHandler Handler => new(_sessions, _clock.ToCanteenClock());

    private DateTime Now => _clock.GetUtcNow().UtcDateTime;

    [Fact]
    [Trait("Rule", "R44")]
    public async Task Given_ThreeSessions_When_Listing_Then_TheOneAskingComesFirstThenTheLastSeen()
    {
        var older = AccountSession.Start(Ana, "Chrome · Android", Now.AddDays(-2)).Value;
        var here = AccountSession.Start(Ana, "Edge · Windows", Now.AddDays(-3)).Value;
        var newer = AccountSession.Start(Ana, "Safari · iPhone", Now.AddHours(-1)).Value;
        await _sessions.AddAsync(older);
        await _sessions.AddAsync(here);
        await _sessions.AddAsync(newer);

        var result = await Handler.HandleAsync(new GetMySessionsQuery(Ana, here.Id), CancellationToken.None);

        result.Value.Sessions.Select(session => session.Id).Should().Equal(here.Id, newer.Id, older.Id);
        result.Value.Sessions.Select(session => session.Current).Should().Equal(true, false, false);
        result.Value.Sessions[0].Should().Be(new SessionResponse(here.Id, "Edge · Windows", Now.AddDays(-3), Now.AddDays(-3), true));
    }

    [Fact]
    [Trait("Rule", "R44")]
    public async Task Given_AnExpiredSessionAndAnotherAccounts_When_Listing_Then_LeavesBothOut()
    {
        var open = AccountSession.Start(Ana, null, Now).Value;
        await _sessions.AddAsync(open);
        await _sessions.AddAsync(AccountSession.Start(Ana, null, Now - AccountSession.IdleLimit).Value);
        await _sessions.AddAsync(AccountSession.Start(Guid.CreateVersion7(), null, Now).Value);

        var result = await Handler.HandleAsync(new GetMySessionsQuery(Ana, null), CancellationToken.None);

        result.Value.Sessions.Should().ContainSingle().Which.Id.Should().Be(open.Id);
    }

    [Fact]
    [Trait("Rule", "R44")]
    public async Task Given_NoSession_When_Listing_Then_ReturnsAnEmptyList()
    {
        var result = await Handler.HandleAsync(new GetMySessionsQuery(Ana, Guid.CreateVersion7()), CancellationToken.None);

        result.Value.Sessions.Should().BeEmpty();
    }
}
