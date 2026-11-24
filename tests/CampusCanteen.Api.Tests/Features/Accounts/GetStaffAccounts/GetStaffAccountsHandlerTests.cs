using CampusCanteen.Api.Features.Accounts.GetStaffAccounts;
using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.Tests.Features.Accounts.GetStaffAccounts;

public class GetStaffAccountsHandlerTests
{
    [Fact]
    [Trait("Rule", "R18")]
    public async Task Given_EveryRole_When_GettingStaff_Then_ReturnsOnlyManagersAndCounterStaffActiveOrNot()
    {
        var accounts = new FakeAccountRepository(
            AccountBuilder.With("student@student.example"),
            AccountBuilder.With("manager@canteen.example", AccountRole.Manager),
            AccountBuilder.With("admin@canteen.example", AccountRole.Administrator),
            AccountBuilder.Deactivated("counter@canteen.example", AccountRole.CounterStaff));
        var handler = new GetStaffAccountsHandler(accounts);

        var result = await handler.HandleAsync(new GetStaffAccountsQuery(), CancellationToken.None);

        result.Value.Select(a => (a.Email, a.Role, a.IsActive)).Should().Equal(
            ("counter@canteen.example", "CounterStaff", false),
            ("manager@canteen.example", "Manager", true));
    }

    [Fact]
    public async Task Given_NoStaff_When_GettingStaff_Then_ReturnsAnEmptyList()
    {
        var handler = new GetStaffAccountsHandler(new FakeAccountRepository(AccountBuilder.With("student@student.example")));

        var result = await handler.HandleAsync(new GetStaffAccountsQuery(), CancellationToken.None);

        result.Value.Should().BeEmpty();
    }
}
