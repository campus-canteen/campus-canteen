using CampusCanteen.Api.Common.Email;

namespace CampusCanteen.Api.Tests.Common.Email;

/// <summary>The email settings' check at startup (D53, D55): every problem named, so a bad configuration never serves.</summary>
public sealed class EmailOptionsTests
{
    private const string From = "CampusCanteen <campuscanteen@example.com>";

    [Fact]
    public void Given_GmailsSettingsWithTheAccount_When_Checking_Then_HasNoProblem()
    {
        var options = Smtp(new SmtpSettings { Host = "smtp.gmail.com", UserName = "campuscanteen@example.com", Password = "app-password" });

        var problems = options.Problems();

        problems.Should().BeEmpty();
    }

    [Fact]
    public void Given_ThePickupFolderAndASender_When_Checking_Then_HasNoProblem()
    {
        var options = new EmailOptions { Mode = EmailMode.PickupFolder, From = From, PickupDirectory = "../../.mail" };

        var problems = options.Problems();

        problems.Should().BeEmpty();
    }

    [Fact]
    public void Given_TheDefaults_When_Checking_Then_NamesTheMissingSenderAndHost()
    {
        var options = new EmailOptions();

        var problems = options.Problems();

        problems.Should().Equal("Email:From is missing.", "Email:Smtp:Host is missing.");
    }

    [Theory]
    [InlineData("CampusCanteen")]
    [InlineData("CampusCanteen <no address>")]
    public void Given_ASenderThatIsNotAnAddress_When_Checking_Then_SaysSo(string from)
    {
        var options = new EmailOptions { Mode = EmailMode.PickupFolder, From = from, PickupDirectory = "mail" };

        var problems = options.Problems();

        problems.Should().ContainSingle().Which.Should().StartWith("Email:From is not an email address");
    }

    [Fact]
    public void Given_ThePickupFolderWithoutAFolder_When_Checking_Then_NamesIt()
    {
        var options = new EmailOptions { Mode = EmailMode.PickupFolder, From = From };

        var problems = options.Problems();

        problems.Should().Equal("Email:PickupDirectory is missing.");
    }

    [Fact]
    public void Given_AModeThatDoesNotExist_When_Checking_Then_NamesTheModes()
    {
        var options = new EmailOptions { Mode = (EmailMode)7, From = From };

        var problems = options.Problems();

        problems.Should().Equal("Email:Mode must be Smtp, GmailApi or PickupFolder.");
    }

    [Theory]
    [MemberData(nameof(BadSmtpSettings))]
    public void Given_SmtpSettingsWithOneProblem_When_Checking_Then_NamesThatSetting(SmtpSettings smtp, string expected)
    {
        var options = Smtp(smtp);

        var problems = options.Problems();

        problems.Should().ContainSingle().Which.Should().StartWith(expected);
    }

    [Fact]
    public void Given_AUserNameWithoutAPassword_When_Checking_Then_SaysWhereThePasswordGoes()
    {
        var options = Smtp(new SmtpSettings { Host = "smtp.gmail.com", UserName = "campuscanteen@example.com" });

        var problems = options.Problems();

        problems.Should().ContainSingle().Which.Should().Contain("user secrets").And.Contain("Email__Smtp__Password");
    }

    [Fact]
    public void Given_GmailsApiWithTheTeamAccountsClientAndToken_When_Checking_Then_HasNoProblem()
    {
        var options = Gmail(new GmailSettings { ClientId = "client", ClientSecret = "secret", RefreshToken = "refresh" });

        var problems = options.Problems();

        problems.Should().BeEmpty();
    }

    [Fact]
    public void Given_GmailsApiWithNothingSet_When_Checking_Then_NamesEachSecretAndWhereItGoes()
    {
        var options = Gmail(new GmailSettings());

        var problems = options.Problems();

        problems.Should().HaveCount(3).And.OnlyContain(problem => problem.Contains("tools/with-secrets.sh", StringComparison.Ordinal));
        problems.Should().Contain(problem => problem.StartsWith("Email:Gmail:ClientId", StringComparison.Ordinal))
            .And.Contain(problem => problem.StartsWith("Email:Gmail:ClientSecret", StringComparison.Ordinal))
            .And.Contain(problem => problem.StartsWith("Email:Gmail:RefreshToken", StringComparison.Ordinal));
    }

    [Theory]
    [MemberData(nameof(BadGmailSettings))]
    public void Given_GmailSettingsWithOneProblem_When_Checking_Then_NamesThatSetting(GmailSettings gmail, string expected)
    {
        var options = Gmail(gmail);

        var problems = options.Problems();

        problems.Should().ContainSingle().Which.Should().StartWith(expected);
    }

    public static TheoryData<GmailSettings, string> BadGmailSettings() => new()
    {
        { new GmailSettings { ClientId = "client", ClientSecret = "secret", RefreshToken = "refresh", TimeoutSeconds = 0 }, "Email:Gmail:TimeoutSeconds" },
        { new GmailSettings { ClientId = "client", ClientSecret = "secret", RefreshToken = "refresh", TokenUri = new Uri("/token", UriKind.Relative) }, "Email:Gmail:TokenUri and SendUri" },
        { new GmailSettings { ClientId = "client", ClientSecret = "secret", RefreshToken = "refresh", SendUri = null! }, "Email:Gmail:TokenUri and SendUri" },
    };

    public static TheoryData<SmtpSettings, string> BadSmtpSettings() => new()
    {
        { new SmtpSettings { Host = " " }, "Email:Smtp:Host is missing" },
        { new SmtpSettings { Host = "smtp.gmail.com", Port = 0 }, "Email:Smtp:Port" },
        { new SmtpSettings { Host = "smtp.gmail.com", Port = 65536 }, "Email:Smtp:Port" },
        { new SmtpSettings { Host = "smtp.gmail.com", Security = (SmtpSecurity)9 }, "Email:Smtp:Security" },
        { new SmtpSettings { Host = "smtp.gmail.com", TimeoutSeconds = 0 }, "Email:Smtp:TimeoutSeconds" },
        { new SmtpSettings { Host = "smtp.gmail.com", UserName = "campuscanteen@example.com" }, "Email:Smtp:Password is missing" },
    };

    private static EmailOptions Smtp(SmtpSettings smtp) => new() { Mode = EmailMode.Smtp, From = From, Smtp = smtp };

    private static EmailOptions Gmail(GmailSettings gmail) => new() { Mode = EmailMode.GmailApi, From = From, Gmail = gmail };
}
