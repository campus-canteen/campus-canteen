using CampusCanteen.Api.Features.Sessions.SignOutEverywhere;
using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.Tests.Features.Sessions.SignOutEverywhere;

public class SignOutEverywhereHandlerTests
{
    private static readonly Guid Ana = Guid.CreateVersion7();
    private static readonly DateTime Now = TestClock.MondayMorning().GetUtcNow().UtcDateTime;

    [Fact]
    [Trait("Rule", "R44")]
    public async Task Given_ThreeSessionsOfMineAndOneOfAnother_When_SigningOutEverywhere_Then_RemovesAllMineAndSavesOnce()
    {
        var other = AccountSession.Start(Guid.CreateVersion7(), null, Now).Value;
        var sessions = new FakeAccountSessionRepository(
            AccountSession.Start(Ana, null, Now).Value, AccountSession.Start(Ana, null, Now).Value, AccountSession.Start(Ana, null, Now).Value, other);
        var unitOfWork = new FakeUnitOfWork();

        var result = await new SignOutEverywhereHandler(sessions, unitOfWork).HandleAsync(new SignOutEverywhereCommand(Ana), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        sessions.Sessions.Should().ContainSingle().Which.Should().Be(other);
        unitOfWork.SaveCount.Should().Be(1);
    }
}
