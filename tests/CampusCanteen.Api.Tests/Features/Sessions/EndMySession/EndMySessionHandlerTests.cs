using CampusCanteen.Api.Features.Sessions.EndMySession;
using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.Tests.Features.Sessions.EndMySession;

public class EndMySessionHandlerTests
{
    private static readonly Guid Ana = Guid.CreateVersion7();
    private static readonly DateTime Now = TestClock.MondayMorning().GetUtcNow().UtcDateTime;

    private readonly AccountSession _phone = AccountSession.Start(Ana, "Safari · iPhone", Now).Value;
    private readonly AccountSession _other = AccountSession.Start(Guid.CreateVersion7(), null, Now).Value;
    private readonly FakeAccountSessionRepository _sessions;
    private readonly FakeUnitOfWork _unitOfWork = new();

    public EndMySessionHandlerTests() => _sessions = new(_phone, _other);

    private EndMySessionHandler Handler => new(_sessions, _unitOfWork);

    [Fact]
    [Trait("Rule", "R44")]
    public async Task Given_OneOfMySessions_When_Ending_Then_RemovesItAndSavesOnce()
    {
        var result = await Handler.HandleAsync(new EndMySessionCommand(Ana, _phone.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _sessions.Sessions.Should().ContainSingle().Which.Should().Be(_other);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R44")]
    public async Task Given_AnotherAccountsSession_When_Ending_Then_ReturnsNotFoundAndRemovesNothing()
    {
        var result = await Handler.HandleAsync(new EndMySessionCommand(Ana, _other.Id), CancellationToken.None);

        result.Error.Code.Should().Be("Session.NotFound");
        _sessions.Sessions.Should().HaveCount(2);
        _unitOfWork.SaveCount.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R44")]
    public async Task Given_AnUnknownSession_When_Ending_Then_ReturnsNotFound()
    {
        var result = await Handler.HandleAsync(new EndMySessionCommand(Ana, Guid.CreateVersion7()), CancellationToken.None);

        result.Error.Code.Should().Be("Session.NotFound");
    }

    [Fact]
    [Trait("Rule", "R44")]
    public async Task Given_TheSaveFails_When_Ending_Then_ReturnsItsError()
    {
        _unitOfWork.NextSaveError = ConcurrencyErrors.Conflict;

        var result = await Handler.HandleAsync(new EndMySessionCommand(Ana, _phone.Id), CancellationToken.None);

        result.Error.Code.Should().Be("Concurrency.Conflict");
    }
}
