using CampusCanteen.Api.Features.Waitlists.LeaveWaitlist;
using CampusCanteen.Domain.Waitlists;

namespace CampusCanteen.Api.Tests.Features.Waitlists.LeaveWaitlist;

[Trait("Rule", "R41")]
public sealed class LeaveWaitlistHandlerTests
{
    private static readonly DateOnly Monday = new(2026, 11, 2);
    private static readonly DateTime Now = new(2026, 11, 2, 7, 30, 0, DateTimeKind.Utc);

    private readonly Guid _student = Guid.CreateVersion7();
    private readonly Guid _soup = Guid.CreateVersion7();
    private readonly FakeUnitOfWork _unitOfWork = new();

    [Fact]
    public async Task Given_Waiting_When_Leaving_Then_RemovesOnlyThatEntryAndSaves()
    {
        var other = WaitlistEntry.Join(_student, Monday, Guid.CreateVersion7(), Now).Value;
        var waitlists = new FakeWaitlistRepository(WaitlistEntry.Join(_student, Monday, _soup, Now).Value, other);

        var result = await new LeaveWaitlistHandler(waitlists, _unitOfWork).HandleAsync(new(_student, Monday, _soup), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        waitlists.Entries.Should().Equal(other);
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Given_NotWaiting_When_Leaving_Then_Succeeds()
    {
        var handler = new LeaveWaitlistHandler(new FakeWaitlistRepository(), _unitOfWork);

        var result = await handler.HandleAsync(new(_student, Monday, _soup), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Given_NoDay_When_Leaving_Then_ReturnsMenuDateRequired()
    {
        var handler = new LeaveWaitlistHandler(new FakeWaitlistRepository(), _unitOfWork);

        var result = await handler.HandleAsync(new(_student, default, _soup), CancellationToken.None);

        result.Error.Code.Should().Be("Waitlist.MenuDateRequired");
        _unitOfWork.SaveCount.Should().Be(0);
    }
}
