using System.Text.Json;

using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Tools.Tests;

/// <summary>The development credentials the Seed tool makes per machine and per CI run (D69, F8, teacher's review MIN-08).</summary>
public sealed class DevAccountsTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("dev-accounts-").FullName;

    [Fact]
    public void Given_NewCredentials_When_Generated_Then_TheThreeStaffAccountsAreThereAndTheDomainAcceptsEachOne()
    {
        var accounts = DevAccounts.Generate();

        accounts.Select(account => (account.Email, account.Role)).Should().Equal(
            ("manager@canteen.example", AccountRole.Manager),
            ("counter@canteen.example", AccountRole.CounterStaff),
            ("admin@canteen.example", AccountRole.Administrator));
        accounts.Should().OnlyContain(account => account.Name.EndsWith("(SYNTHETIC)", StringComparison.Ordinal));
        foreach (var account in accounts)
        {
            Account.CanCreate(account.Email, account.Name, account.Password).IsSuccess.Should().BeTrue();
            Account.Create(account.Email, account.Name, "a-hash", account.Role, account.TotpSecret).IsSuccess.Should().BeTrue();
        }
    }

    [Fact]
    [Trait("Rule", "R17")]
    public void Given_NewCredentials_When_Generated_Then_OnlyTheAdministratorHasASecretOf32Base32Characters()
    {
        var accounts = DevAccounts.Generate();

        accounts.Where(account => account.Role != AccountRole.Administrator).Should().OnlyContain(account => account.TotpSecret == null);
        accounts[2].TotpSecret.Should().MatchRegex("^[A-Z2-7]{32}$");
    }

    [Fact]
    public void Given_TwoGenerations_When_Compared_Then_EveryPasswordAndTheSecretDiffer()
    {
        var first = DevAccounts.Generate();
        var second = DevAccounts.Generate();

        first.Select(account => account.Password).Should().NotIntersectWith(second.Select(account => account.Password));
        first.Select(account => account.Password).Should().OnlyHaveUniqueItems()
            .And.OnlyContain(password => password.Length == DevAccounts.PasswordLength);
        first[2].TotpSecret.Should().NotBe(second[2].TotpSecret);
    }

    [Fact]
    public void Given_Credentials_When_WrittenForTheApi_Then_TheFileIsAccountsSeedWithEveryField()
    {
        var accounts = DevAccounts.Generate();

        using var json = JsonDocument.Parse(DevAccounts.SettingsJson(accounts));

        var seed = json.RootElement.GetProperty("Accounts").GetProperty("Seed");
        seed.GetArrayLength().Should().Be(3);
        seed[0].GetProperty("Role").GetString().Should().Be("Manager");
        seed[0].GetProperty("Password").GetString().Should().Be(accounts[0].Password);
        seed[0].TryGetProperty("TotpSecret", out _).Should().BeFalse();
        seed[2].GetProperty("TotpSecret").GetString().Should().Be(accounts[2].TotpSecret);
        json.RootElement.GetProperty("_comment").GetString().Should().Contain("SYNTHETIC");
    }

    [Fact]
    public void Given_Credentials_When_WrittenForNewman_Then_TheGlobalsHoldTheCollectionsFourVariables()
    {
        var accounts = DevAccounts.Generate();

        using var json = JsonDocument.Parse(DevAccounts.PostmanGlobalsJson(accounts));

        json.RootElement.GetProperty("_postman_variable_scope").GetString().Should().Be("globals");
        var values = json.RootElement.GetProperty("values").EnumerateArray()
            .ToDictionary(value => value.GetProperty("key").GetString()!, value => value.GetProperty("value").GetString());
        values.Should().Equal(new Dictionary<string, string?>
        {
            ["managerPassword"] = accounts[0].Password,
            ["counterPassword"] = accounts[1].Password,
            ["adminPassword"] = accounts[2].Password,
            ["adminTotpSecret"] = accounts[2].TotpSecret,
        });
    }

    [Fact]
    public void Given_NoFileYet_When_Writing_Then_BothFilesAreWritten()
    {
        var written = DevAccounts.Write(_folder, force: false, DevAccounts.Generate());

        written.Should().BeTrue();
        File.Exists(Path.Combine(_folder, DevAccounts.SettingsFile)).Should().BeTrue();
        File.Exists(Path.Combine(_folder, DevAccounts.PostmanFile)).Should().BeTrue();
    }

    [Fact]
    public void Given_AFileAlready_When_WritingWithoutForce_Then_ItIsKeptAsItWas()
    {
        DevAccounts.Write(_folder, force: false, DevAccounts.Generate());
        var before = File.ReadAllText(Path.Combine(_folder, DevAccounts.SettingsFile));

        var written = DevAccounts.Write(_folder, force: false, DevAccounts.Generate());

        written.Should().BeFalse();
        File.ReadAllText(Path.Combine(_folder, DevAccounts.SettingsFile)).Should().Be(before);
    }

    [Fact]
    public void Given_AFileAlready_When_WritingWithForce_Then_ItIsReplaced()
    {
        DevAccounts.Write(_folder, force: false, DevAccounts.Generate());
        var before = File.ReadAllText(Path.Combine(_folder, DevAccounts.SettingsFile));

        var written = DevAccounts.Write(_folder, force: true, DevAccounts.Generate());

        written.Should().BeTrue();
        File.ReadAllText(Path.Combine(_folder, DevAccounts.SettingsFile)).Should().NotBe(before);
    }

    [Theory]
    [InlineData(new[] { "--dev-accounts" }, ".", false)]
    [InlineData(new[] { "--dev-accounts", "--force" }, ".", true)]
    [InlineData(new[] { "--dev-accounts", "--out", "some/folder", "--force" }, "some/folder", true)]
    public void Given_ValidArguments_When_Parsing_Then_ReturnsTheFolderAndForce(string[] args, string folder, bool force)
    {
        var options = DevAccountsOptions.Parse(args);

        options.Should().Be(new DevAccountsOptions(folder, force));
    }

    [Theory]
    [InlineData("")]
    [InlineData("--weeks 26")]
    [InlineData("--dev-accounts --out")]
    [InlineData("--dev-accounts --weeks 26")]
    public void Given_InvalidArguments_When_Parsing_Then_ReturnsNull(string args)
    {
        DevAccountsOptions.Parse(args.Split(' ', StringSplitOptions.RemoveEmptyEntries)).Should().BeNull();
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);
}
