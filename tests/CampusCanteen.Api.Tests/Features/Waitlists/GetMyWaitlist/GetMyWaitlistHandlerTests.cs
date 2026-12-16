using CampusCanteen.Api.Features.Waitlists.GetMyWaitlist;
using CampusCanteen.Domain.Waitlists;

namespace CampusCanteen.Api.Tests.Features.Waitlists.GetMyWaitlist;

[Trait("Rule", "R41")]
public sealed class GetMyWaitlistHandlerTests
{
    private static readonly DateOnly Monday = new(2026, 11, 2);
    private static readonly DateTime Now = new(2026, 11, 2, 7, 30, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Given_EntriesOnSeveralDays_When_Reading_Then_ReturnsOnlyTheStudentsDishesOfThatDay()
    {
        var student = Guid.CreateVersion7();
        var soup = Guid.CreateVersion7();
        var waitlists = new FakeWaitlistRepository(
            WaitlistEntry.Join(student, Monday, soup, Now).Value,
            WaitlistEntry.Join(student, Monday.AddDays(1), Guid.CreateVersion7(), Now).Value,
            WaitlistEntry.Join(Guid.CreateVersion7(), Monday, Guid.CreateVersion7(), Now).Value);

        var result = await new GetMyWaitlistHandler(waitlists).HandleAsync(new(student, Monday), CancellationToken.None);

        result.Value.MenuDate.Should().Be(Monday);
        result.Value.MenuItemIds.Should().Equal(soup);
    }

    [Fact]
    public async Task Given_NoDay_When_Reading_Then_ReturnsMenuDateRequired()
    {
        var handler = new GetMyWaitlistHandler(new FakeWaitlistRepository());

        var result = await handler.HandleAsync(new(Guid.CreateVersion7(), default), CancellationToken.None);

        result.Error.Code.Should().Be("Waitlist.MenuDateRequired");
    }
}
