using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Domain.Tests.Accounts;

public class AccountTests
{
    private const string Hash = "hash-of-a-password";

    [Fact]
    [Trait("Rule", "R15")]
    public void Given_EmailWithSpacesAndCapitals_When_Creating_Then_StoresItTrimmedInLowerCase()
    {
        var account = Account.Create("  Ana.Pop@Student.Example ", " Ana Pop ", Hash, AccountRole.Student);

        account.Value.Email.Should().Be("ana.pop@student.example");
        account.Value.Name.Should().Be("Ana Pop");
        account.Value.PasswordHash.Should().Be(Hash);
        account.Value.Role.Should().Be(AccountRole.Student);
        account.Value.Id.Version.Should().Be(7);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void Given_NoEmail_When_Creating_Then_ReturnsEmailRequired(string? email)
    {
        var account = Account.Create(email, "Ana", Hash, AccountRole.Student);

        account.Error.Code.Should().Be("Account.EmailRequired");
    }

    [Theory]
    [InlineData("ana")]
    [InlineData("@student.example")]
    [InlineData("ana@")]
    [InlineData("ana@student")]
    [InlineData("ana@@student.example")]
    [InlineData("ana@student@example.ro")]
    [InlineData("ana pop@student.example")]
    [InlineData("ana@.example")]
    [InlineData("ana@student.")]
    public void Given_NotAnEmail_When_Creating_Then_ReturnsEmailInvalid(string email)
    {
        var account = Account.Create(email, "Ana", Hash, AccountRole.Student);

        account.Error.Code.Should().Be("Account.EmailInvalid");
    }

    [Fact]
    public void Given_EmailLongerThan254_When_Creating_Then_ReturnsEmailInvalid()
    {
        var email = new string('a', 250) + "@x.ro";

        var account = Account.Create(email, "Ana", Hash, AccountRole.Student);

        account.Error.Code.Should().Be("Account.EmailInvalid");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void Given_NoName_When_Creating_Then_ReturnsNameRequired(string? name)
    {
        var account = Account.Create("ana@student.example", name, Hash, AccountRole.Student);

        account.Error.Code.Should().Be("Account.NameRequired");
    }

    [Fact]
    public void Given_NameOf101Characters_When_Creating_Then_ReturnsNameTooLong()
    {
        var account = Account.Create("ana@student.example", new string('n', 101), Hash, AccountRole.Student);

        account.Error.Code.Should().Be("Account.NameTooLong");
    }

    [Fact]
    public void Given_NameOf100CharactersAfterTrimming_When_Creating_Then_Succeeds()
    {
        var account = Account.Create("ana@student.example", $"  {new string('n', 100)}  ", Hash, AccountRole.Manager);

        account.Value.Name.Should().HaveLength(100);
        account.Value.Role.Should().Be(AccountRole.Manager);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_NoPasswordHash_When_Creating_Then_Throws(string? hash)
    {
        var create = () => Account.Create("ana@student.example", "Ana", hash!, AccountRole.Student);

        create.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Given_ValidDetails_When_CheckingCanCreate_Then_Succeeds()
    {
        var check = Account.CanCreate("ana@student.example", "Ana", "eight-ch");

        check.IsSuccess.Should().BeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("seven-c")]
    public void Given_PasswordUnder8Characters_When_CheckingCanCreate_Then_ReturnsPasswordTooShort(string? password)
    {
        var check = Account.CanCreate("ana@student.example", "Ana", password);

        check.Error.Code.Should().Be("Account.PasswordTooShort");
    }

    [Fact]
    public void Given_PasswordOf128Characters_When_CheckingCanCreate_Then_Succeeds()
    {
        var check = Account.CanCreate("ana@student.example", "Ana", new string('p', 128));

        check.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Given_PasswordOf129Characters_When_CheckingCanCreate_Then_ReturnsPasswordTooLong()
    {
        var check = Account.CanCreate("ana@student.example", "Ana", new string('p', 129));

        check.Error.Code.Should().Be("Account.PasswordTooLong");
    }

    [Fact]
    public void Given_BadEmailAndBadPassword_When_CheckingCanCreate_Then_ReturnsTheEmailErrorFirst()
    {
        var check = Account.CanCreate("not-an-email", "Ana", "short");

        check.Error.Code.Should().Be("Account.EmailInvalid");
    }

    [Fact]
    public void Given_NoName_When_CheckingCanCreate_Then_ReturnsNameRequired()
    {
        var check = Account.CanCreate("ana@student.example", " ", "long-enough");

        check.Error.Code.Should().Be("Account.NameRequired");
    }

    [Fact]
    public void Given_NullEmail_When_Normalizing_Then_Throws()
    {
        var normalize = () => Account.NormalizeEmail(null!);

        normalize.Should().Throw<ArgumentNullException>();
    }
}
