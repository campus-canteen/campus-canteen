using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Domain.Tests.Accounts;

public class AccountSessionTests
{
    private static readonly Guid Ana = Guid.CreateVersion7();
    private static readonly DateTime Now = new(2026, 11, 2, 7, 30, 0, DateTimeKind.Utc);

    [Fact]
    [Trait("Rule", "R44")]
    public void Given_AnAccountAndADevice_When_Starting_Then_SignedInAndSeenNow()
    {
        var session = AccountSession.Start(Ana, "  Edge · Windows ", Now).Value;

        session.Id.Should().NotBeEmpty();
        session.AccountId.Should().Be(Ana);
        session.Device.Should().Be("Edge · Windows");
        session.SignedInAtUtc.Should().Be(Now);
        session.LastSeenAtUtc.Should().Be(Now);
    }

    [Theory]
    [Trait("Rule", "R44")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_NoDevice_When_Starting_Then_TheDeviceIsNull(string? device)
    {
        var session = AccountSession.Start(Ana, device, Now).Value;

        session.Device.Should().BeNull();
    }

    [Theory]
    [Trait("Rule", "R44")]
    [InlineData(100, 100)]
    [InlineData(101, 100)]
    public void Given_ALongDevice_When_Starting_Then_KeepsAtMostTheMaximum(int length, int kept)
    {
        var session = AccountSession.Start(Ana, new string('x', length), Now).Value;

        session.Device.Should().HaveLength(kept);
    }

    [Fact]
    public void Given_NoAccount_When_Starting_Then_ReturnsAccountRequired()
    {
        var result = AccountSession.Start(Guid.Empty, null, Now);

        result.Error.Code.Should().Be("Session.AccountRequired");
    }

    [Fact]
    public void Given_ALocalInstant_When_Starting_Then_Throws()
    {
        var act = () => AccountSession.Start(Ana, null, DateTime.SpecifyKind(Now, DateTimeKind.Local));

        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [Trait("Rule", "R44")]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    public void Given_TheIdleLimitAndASecondBefore_When_Asking_Then_ExpiredOnlyAtTheLimit(int secondsFromLimit, bool expired)
    {
        var session = AccountSession.Start(Ana, null, Now).Value;

        session.IsExpired(Now + AccountSession.IdleLimit + TimeSpan.FromSeconds(secondsFromLimit)).Should().Be(expired);
    }

    [Theory]
    [Trait("Rule", "R44")]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    public void Given_TheSeenIntervalAndASecondBefore_When_Asking_Then_DueOnlyAtTheInterval(int secondsFromInterval, bool due)
    {
        var session = AccountSession.Start(Ana, null, Now).Value;

        session.IsDueToBeSeen(Now + AccountSession.SeenInterval + TimeSpan.FromSeconds(secondsFromInterval)).Should().Be(due);
    }

    [Fact]
    public void Given_AnId_When_AskingForNotFound_Then_NamesTheSession()
    {
        var id = Guid.CreateVersion7();

        var error = SessionErrors.NotFound(id);

        error.Code.Should().Be("Session.NotFound");
        error.Type.Should().Be(ErrorType.NotFound);
        error.Message.Should().Contain(id.ToString());
    }
}
