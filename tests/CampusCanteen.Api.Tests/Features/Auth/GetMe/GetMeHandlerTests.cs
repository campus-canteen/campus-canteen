using CampusCanteen.Api.Features.Auth.GetMe;
using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.Tests.Features.Auth.GetMe;

public class GetMeHandlerTests
{
    [Fact]
    public async Task Given_TheSignedInAccountExists_When_Getting_Then_ReturnsItWithoutTheHash()
    {
        var account = AccountBuilder.With("counter@canteen.example", AccountRole.CounterStaff);
        var handler = new GetMeHandler(new FakeAccountRepository(account));

        var result = await handler.HandleAsync(new GetMeQuery(account.Id), CancellationToken.None);

        result.Value.Should().BeEquivalentTo(new { account.Id, Email = "counter@canteen.example", Name = "Ana Pop", Role = "CounterStaff" });
    }

    [Fact]
    public async Task Given_TheAccountNoLongerExists_When_Getting_Then_ReturnsNotFound()
    {
        var handler = new GetMeHandler(new FakeAccountRepository());

        var result = await handler.HandleAsync(new GetMeQuery(Guid.CreateVersion7()), CancellationToken.None);

        result.Error.Code.Should().Be("Account.NotFound");
    }
}
