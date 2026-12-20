using CampusCanteen.Api.Features.Auth.SignOut;
using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.Tests.Features.Auth.SignOut;

public class SignOutHandlerTests
{
    private static readonly DateTime Now = TestClock.MondayMorning().GetUtcNow().UtcDateTime;

    private readonly AccountSession _here = AccountSession.Start(Guid.CreateVersion7(), null, Now).Value;
    private readonly AccountSession _phone = AccountSession.Start(Guid.CreateVersion7(), null, Now).Value;
    private readonly FakeAccountSessionRepository _sessions;
    private readonly FakeUnitOfWork _unitOfWork = new();

    public SignOutHandlerTests() => _sessions = new(_here, _phone);

    private SignOutHandler Handler => new(_sessions, _unitOfWork);

    [Fact]
    [Trait("Rule", "R44")]
    public async Task Given_ASignedInSession_When_SigningOut_Then_RemovesThatSessionAndSavesOnce()
    {
        var result = await Handler.HandleAsync(new SignOutCommand(_here.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _sessions.Sessions.Should().ContainSingle().Which.Should().Be(_phone);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R44")]
    public async Task Given_NobodySignedIn_When_SigningOut_Then_RemovesNothingAndSavesNothing()
    {
        var result = await Handler.HandleAsync(new SignOutCommand(null), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _sessions.Sessions.Should().HaveCount(2);
        _unitOfWork.SaveCount.Should().Be(0);
    }
}
