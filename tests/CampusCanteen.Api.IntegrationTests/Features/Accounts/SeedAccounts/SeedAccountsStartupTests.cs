using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.IntegrationTests.Features.Accounts.SeedAccounts;

/// <summary>The <c>Accounts:Seed</c> entries become accounts when the API starts (D42).</summary>
public sealed class SeedAccountsStartupTests
{
    private static (string Key, string Value)[] ManagerSeed(string password = "dev-manager-2026") =>
    [
        ("Accounts:Seed:0:Email", "manager@canteen.example"),
        ("Accounts:Seed:0:Name", "Canteen Manager (SYNTHETIC)"),
        ("Accounts:Seed:0:Password", password),
        ("Accounts:Seed:0:Role", "Manager"),
    ];

    [Fact]
    public async Task Given_ASeededManager_When_TheApiStarts_Then_TheManagerCanSignInWithThatRole()
    {
        using var factory = new CanteenApiFactory(ManagerSeed());
        using var client = factory.CreateClient();

        var response = await client.SignInAsync("manager@canteen.example", "dev-manager-2026");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<AccountResponse>())!.Role.Should().Be("Manager");
        var stored = await factory.InDatabaseAsync(db => db.Accounts.AsNoTracking().SingleAsync());
        stored.Role.Should().Be(AccountRole.Manager);
        stored.Name.Should().EndWith("(SYNTHETIC)");
    }

    [Fact]
    public async Task Given_NoSeedSection_When_TheApiStarts_Then_NoAccountExists()
    {
        using var factory = new CanteenApiFactory();
        using var client = factory.CreateClient();

        (await factory.InDatabaseAsync(db => db.Accounts.CountAsync())).Should().Be(0);
    }

    [Fact]
    public void Given_ASeedEntryTheDomainRefuses_When_TheApiStarts_Then_ItDoesNotStartAndNamesTheError()
    {
        using var factory = new CanteenApiFactory(ManagerSeed(password: "short"));

        var start = () => factory.CreateClient();

        start.Should().Throw<InvalidOperationException>().WithMessage("*Accounts:Seed*Account.PasswordTooShort*");
    }
}
