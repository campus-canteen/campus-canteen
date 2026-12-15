using CampusCanteen.Api.Features.Accounts.SeedAccounts;
using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Domain.Accounts;

using Microsoft.AspNetCore.Hosting;

namespace CampusCanteen.Api.IntegrationTests.Features.Accounts.SeedAccounts;

/// <summary>The <c>Accounts:Seed</c> entries become accounts when the API starts (D42).</summary>
public sealed class SeedAccountsStartupTests
{
    private const string SeedPassword = "seeded-in-a-test";

    private static (string Key, string Value)[] ManagerSeed(string password = SeedPassword) =>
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

        var response = await client.SignInAsync("manager@canteen.example", SeedPassword);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<AccountResponse>())!.Role.Should().Be("Manager");
        var stored = await factory.InDatabaseAsync(db => db.Accounts.AsNoTracking().SingleAsync());
        stored.Role.Should().Be(AccountRole.Manager);
        stored.Name.Should().EndWith("(SYNTHETIC)");
    }

    [Fact]
    [Trait("Rule", "R17")]
    public async Task Given_ASeededAdministratorWithASecret_When_SigningInWithItsCode_Then_Returns200AndTheSecretIsStored()
    {
        using var factory = new CanteenApiFactory(
            ("Accounts:Seed:0:Email", "admin@canteen.example"),
            ("Accounts:Seed:0:Name", "Administrator (SYNTHETIC)"),
            ("Accounts:Seed:0:Password", SeedPassword),
            ("Accounts:Seed:0:Role", "Administrator"),
            ("Accounts:Seed:0:TotpSecret", CanteenApiFactoryBase.TestTotpSecret));
        using var client = factory.CreateClient();

        var response = await client.SignInAsync("admin@canteen.example", SeedPassword, factory.CurrentCode());

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<AccountResponse>())!.Role.Should().Be("Administrator");
        var stored = await factory.InDatabaseAsync(db => db.Accounts.AsNoTracking().SingleAsync());
        stored.TotpSecret.Should().Be(CanteenApiFactoryBase.TestTotpSecret);
    }

    [Fact]
    [Trait("Rule", "R17")]
    public void Given_ASeededAdministratorWithoutASecret_When_TheApiStarts_Then_ItDoesNotStart()
    {
        using var factory = new CanteenApiFactory(
            ("Accounts:Seed:0:Email", "admin@canteen.example"),
            ("Accounts:Seed:0:Name", "Administrator (SYNTHETIC)"),
            ("Accounts:Seed:0:Password", SeedPassword),
            ("Accounts:Seed:0:Role", "Administrator"));

        var start = () => factory.CreateClient();

        start.Should().Throw<InvalidOperationException>().WithMessage("*Accounts:Seed*Account.TotpSecretInvalid*");
    }

    [Fact]
    public async Task Given_NoSeedSection_When_TheApiStarts_Then_NoAccountExists()
    {
        using var factory = new CanteenApiFactory();
        using var client = factory.CreateClient();

        (await factory.InDatabaseAsync(db => db.Accounts.CountAsync())).Should().Be(0);
    }

    [Fact]
    public void Given_ASeedEntryWithoutAPassword_When_TheApiStarts_Then_ItDoesNotStartAndSaysTheCommandThatMakesThem()
    {
        using var factory = new CanteenApiFactory(ManagerSeed()[..2].Append(("Accounts:Seed:0:Role", "Manager")).ToArray());

        var start = () => factory.CreateClient();

        start.Should().Throw<InvalidOperationException>()
            .WithMessage("*no password for manager@canteen.example*tools/CampusCanteen.Seed -- --dev-accounts*");
    }

    [Fact]
    public void Given_DevelopmentWithoutItsCredentialsFile_When_TheApiStarts_Then_ItDoesNotStartAndSaysTheCommandThatMakesIt()
    {
        var missing = Path.Combine(Path.GetTempPath(), $"no-dev-accounts-{Guid.NewGuid():N}.json");
        using var factory = new CanteenApiFactory(
            (WebHostDefaults.EnvironmentKey, "Development"), (DevAccountsFile.SettingKey, missing));

        var start = () => factory.CreateClient();

        start.Should().Throw<InvalidOperationException>()
            .WithMessage($"No development credentials:*{Path.GetFileName(missing)} does not exist*tools/CampusCanteen.Seed -- --dev-accounts*");
    }

    [Fact]
    [Trait("Rule", "R17")]
    public async Task Given_DevelopmentWithItsCredentialsFile_When_TheApiStarts_Then_TheFilesAccountsSignInWithItsPasswordAndCode()
    {
        var file = Path.Combine(Path.GetTempPath(), $".dev-accounts-{Guid.NewGuid():N}.json");
        await File.WriteAllTextAsync(file, $$"""
            { "Accounts": { "Seed": [
              { "Email": "manager@canteen.example", "Name": "Canteen Manager (SYNTHETIC)", "Role": "Manager", "Password": "{{SeedPassword}}" },
              { "Email": "admin@canteen.example", "Name": "Administrator (SYNTHETIC)", "Role": "Administrator", "Password": "{{SeedPassword}}",
                "TotpSecret": "{{CanteenApiFactoryBase.TestTotpSecret}}" }
            ] } }
            """);
        try
        {
            using var factory = new CanteenApiFactory((WebHostDefaults.EnvironmentKey, "Development"), (DevAccountsFile.SettingKey, file));
            using var client = factory.CreateClient();

            (await client.SignInAsync("manager@canteen.example", SeedPassword)).StatusCode.Should().Be(HttpStatusCode.OK);
            using var admin = factory.CreateClient();
            (await admin.SignInAsync("admin@canteen.example", SeedPassword, factory.CurrentCode())).StatusCode.Should().Be(HttpStatusCode.OK);
            (await factory.InDatabaseAsync(db => db.Accounts.CountAsync())).Should().Be(2);
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Fact]
    public void Given_ASeedEntryTheDomainRefuses_When_TheApiStarts_Then_ItDoesNotStartAndNamesTheError()
    {
        using var factory = new CanteenApiFactory(ManagerSeed(password: "short"));

        var start = () => factory.CreateClient();

        start.Should().Throw<InvalidOperationException>().WithMessage("*Accounts:Seed*Account.PasswordTooShort*");
    }
}
