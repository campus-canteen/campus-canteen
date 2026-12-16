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

    [Fact]
    public void Given_ANewAccount_When_Creating_Then_ItIsActiveWithoutASecret()
    {
        var account = Account.Create("ana@student.example", "Ana", Hash, AccountRole.Student);

        account.Value.IsActive.Should().BeTrue();
        account.Value.TotpSecret.Should().BeNull();
    }

    [Fact]
    [Trait("Rule", "R17")]
    public void Given_AnAdministratorWithASecretInLowerCaseAndSpaces_When_Creating_Then_StoresItTrimmedInUpperCase()
    {
        var account = Account.Create("admin@canteen.example", "Admin", Hash, AccountRole.Administrator, $"  {Secret.ToLowerInvariant()} ");

        account.Value.TotpSecret.Should().Be(Secret);
    }

    [Theory]
    [Trait("Rule", "R17")]
    [InlineData(null)]
    [InlineData("   ")]
    [InlineData("GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJ")]
    [InlineData("GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJ1")]
    [InlineData("GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ====")]
    public void Given_AnAdministratorWithoutAValidSecret_When_Creating_Then_ReturnsTotpSecretInvalid(string? secret)
    {
        var account = Account.Create("admin@canteen.example", "Admin", Hash, AccountRole.Administrator, secret);

        account.Error.Code.Should().Be("Account.TotpSecretInvalid");
    }

    [Theory]
    [Trait("Rule", "R17")]
    [InlineData(AccountRole.Student)]
    [InlineData(AccountRole.Manager)]
    [InlineData(AccountRole.CounterStaff)]
    public void Given_AnotherRoleWithASecret_When_Creating_Then_ReturnsTotpSecretNotAllowed(AccountRole role)
    {
        var account = Account.Create("ana@canteen.example", "Ana", Hash, role, Secret);

        account.Error.Code.Should().Be("Account.TotpSecretNotAllowed");
    }

    [Fact]
    public void Given_BadEmailAndNoAdministratorSecret_When_Creating_Then_ReturnsTheEmailErrorFirst()
    {
        var account = Account.Create("not-an-email", "Admin", Hash, AccountRole.Administrator);

        account.Error.Code.Should().Be("Account.EmailInvalid");
    }

    [Theory]
    [Trait("Rule", "R18")]
    [InlineData(AccountRole.Manager, true)]
    [InlineData(AccountRole.CounterStaff, true)]
    [InlineData(AccountRole.Student, false)]
    [InlineData(AccountRole.Administrator, false)]
    public void Given_ARole_When_CheckingIsStaffRole_Then_OnlyManagerAndCounterStaffAre(AccountRole role, bool expected)
    {
        var isStaff = Account.IsStaffRole(role);

        isStaff.Should().Be(expected);
    }

    [Theory]
    [Trait("Rule", "R18")]
    [InlineData("Manager", AccountRole.Manager)]
    [InlineData(" counterstaff ", AccountRole.CounterStaff)]
    public void Given_AStaffRoleName_When_ParsingStaffRole_Then_ReturnsTheRole(string name, AccountRole expected)
    {
        var role = Account.ParseStaffRole(name);

        role.Value.Should().Be(expected);
    }

    [Theory]
    [Trait("Rule", "R18")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Student")]
    [InlineData("Administrator")]
    [InlineData("1")]
    [InlineData("Managers")]
    public void Given_NotAStaffRoleName_When_ParsingStaffRole_Then_ReturnsRoleNotStaff(string? name)
    {
        var role = Account.ParseStaffRole(name);

        role.Error.Code.Should().Be("Account.RoleNotStaff");
    }

    [Fact]
    [Trait("Rule", "R18")]
    public void Given_AManager_When_ChangingStaffToCounterStaffAndInactive_Then_ChangesBoth()
    {
        var account = Account.Create("m@canteen.example", "M", Hash, AccountRole.Manager).Value;

        var result = account.ChangeStaff(AccountRole.CounterStaff, false);

        result.IsSuccess.Should().BeTrue();
        account.Role.Should().Be(AccountRole.CounterStaff);
        account.IsActive.Should().BeFalse();
    }

    [Fact]
    [Trait("Rule", "R18")]
    public void Given_ADeactivatedManager_When_ChangingStaffWithNulls_Then_KeepsBoth()
    {
        var account = Account.Create("m@canteen.example", "M", Hash, AccountRole.Manager).Value;
        account.ChangeStaff(null, false);

        var result = account.ChangeStaff(null, null);

        result.IsSuccess.Should().BeTrue();
        account.Role.Should().Be(AccountRole.Manager);
        account.IsActive.Should().BeFalse();
    }

    [Fact]
    [Trait("Rule", "R18")]
    public void Given_ADeactivatedManager_When_ChangingStaffToActive_Then_ReactivatesIt()
    {
        var account = Account.Create("m@canteen.example", "M", Hash, AccountRole.Manager).Value;
        account.ChangeStaff(null, false);

        account.ChangeStaff(null, true);

        account.IsActive.Should().BeTrue();
    }

    [Theory]
    [Trait("Rule", "R18")]
    [InlineData(AccountRole.Student, null)]
    [InlineData(AccountRole.Administrator, Secret)]
    public void Given_AnAccountThatIsNotStaff_When_ChangingStaff_Then_ReturnsNotFoundAndChangesNothing(AccountRole role, string? secret)
    {
        var account = Account.Create("x@canteen.example", "X", Hash, role, secret).Value;

        var result = account.ChangeStaff(AccountRole.Manager, false);

        result.Error.Code.Should().Be("Account.NotFound");
        account.Role.Should().Be(role);
        account.IsActive.Should().BeTrue();
    }

    [Theory]
    [Trait("Rule", "R18")]
    [InlineData(AccountRole.Student)]
    [InlineData(AccountRole.Administrator)]
    public void Given_AManager_When_ChangingStaffToARoleThatIsNotStaff_Then_ReturnsRoleNotStaffAndChangesNothing(AccountRole role)
    {
        var account = Account.Create("m@canteen.example", "M", Hash, AccountRole.Manager).Value;

        var result = account.ChangeStaff(role, false);

        result.Error.Code.Should().Be("Account.RoleNotStaff");
        account.Role.Should().Be(AccountRole.Manager);
        account.IsActive.Should().BeTrue();
    }

    private const string Secret = "GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ";

    [Theory]
    [InlineData("ana@info.uaic.ro")]
    [InlineData("Ana.Pop@INFO.UAIC.RO")]
    [InlineData(" ana@info.uaic.ro ")]
    [Trait("Rule", "R23")]
    public void Given_AnEmailOfAnAllowedDomain_When_CheckingTheStudentDomain_Then_Succeeds(string email)
    {
        var result = Account.CheckStudentDomain(email, ["info.uaic.ro"]);

        result.IsSuccess.Should().BeTrue();
    }

    [Theory]
    [InlineData("ana@student.example")]
    [InlineData("ana@uaic.ro")]
    [InlineData("ana@cs.info.uaic.ro")]
    [InlineData("ana@info.uaic.ro.evil.example")]
    [Trait("Rule", "R23")]
    public void Given_AnEmailOfAnotherDomainOrASubdomain_When_CheckingTheStudentDomain_Then_ReturnsEmailDomainNotAllowed(string email)
    {
        var result = Account.CheckStudentDomain(email, ["info.uaic.ro"]);

        result.Error.Code.Should().Be("Account.EmailDomainNotAllowed");
    }

    [Fact]
    [Trait("Rule", "R23")]
    public void Given_TwoAllowedDomainsWithSpaces_When_CheckingAnEmailOfTheSecond_Then_Succeeds()
    {
        var result = Account.CheckStudentDomain("ana@uaic.ro", ["info.uaic.ro", " UAIC.ro "]);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    [Trait("Rule", "R26")]
    public void Given_ANewAccount_When_Creating_Then_HasASecurityStampOfItsOwn()
    {
        var first = Account.Create("a@canteen.example", "A", Hash, AccountRole.Student).Value;
        var second = Account.Create("b@canteen.example", "B", Hash, AccountRole.Student).Value;

        first.SecurityStamp.Should().HaveLength(32).And.NotBe(second.SecurityStamp);
    }

    [Theory]
    [Trait("Rule", "R15")]
    [InlineData(null, "Account.PasswordTooShort")]
    [InlineData("1234567", "Account.PasswordTooShort")]
    public void Given_APasswordUnder8Characters_When_CheckingPassword_Then_ReturnsPasswordTooShort(string? password, string code)
    {
        var check = Account.CheckPassword(password);

        check.Error.Code.Should().Be(code);
    }

    [Fact]
    [Trait("Rule", "R15")]
    public void Given_APasswordOf129Characters_When_CheckingPassword_Then_ReturnsPasswordTooLong()
    {
        var check = Account.CheckPassword(new string('x', 129));

        check.Error.Code.Should().Be("Account.PasswordTooLong");
    }

    [Theory]
    [Trait("Rule", "R15")]
    [InlineData(8)]
    [InlineData(128)]
    public void Given_APasswordOf8To128Characters_When_CheckingPassword_Then_Succeeds(int length)
    {
        var check = Account.CheckPassword(new string('x', length));

        check.IsSuccess.Should().BeTrue();
    }

    [Theory]
    [Trait("Rule", "R25")]
    [InlineData(null, "Account.EmailRequired")]
    [InlineData("  ", "Account.EmailRequired")]
    [InlineData("ana", "Account.EmailInvalid")]
    [InlineData("ana@info", "Account.EmailInvalid")]
    [InlineData("a na@info.uaic.ro", "Account.EmailInvalid")]
    public void Given_AMissingOrMalformedEmail_When_CheckingEmail_Then_ReturnsItsCode(string? email, string code)
    {
        var check = Account.CheckEmail(email);

        check.Error.Code.Should().Be(code);
    }

    [Fact]
    [Trait("Rule", "R25")]
    public void Given_AnEmailWithSpacesAround_When_CheckingEmail_Then_Succeeds()
    {
        var check = Account.CheckEmail(" Ana@Info.UAIC.ro ");

        check.IsSuccess.Should().BeTrue();
    }

    [Fact]
    [Trait("Rule", "R26")]
    public void Given_AnAccount_When_SettingAPassword_Then_KeepsTheNewHashAndTakesANewStamp()
    {
        var account = Account.Create("a@canteen.example", "A", Hash, AccountRole.Student).Value;
        var stamp = account.SecurityStamp;

        account.SetPassword("hash-of-a-new-password");

        account.PasswordHash.Should().Be("hash-of-a-new-password");
        account.SecurityStamp.Should().HaveLength(32).And.NotBe(stamp);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    public void Given_NoHash_When_SettingAPassword_Then_Throws(string? hash)
    {
        var account = Account.Create("a@canteen.example", "A", Hash, AccountRole.Student).Value;

        var set = () => account.SetPassword(hash!);

        set.Should().Throw<ArgumentException>();
    }

    [Theory]
    [Trait("Rule", "R26")]
    [InlineData(AccountRole.Manager)]
    [InlineData(AccountRole.CounterStaff)]
    public void Given_AStaffAccount_When_ResettingItsPassword_Then_SetsItWithANewStamp(AccountRole role)
    {
        var account = Account.Create("s@canteen.example", "S", Hash, role).Value;
        var stamp = account.SecurityStamp;

        var result = account.ResetStaffPassword("hash-of-a-new-password");

        result.IsSuccess.Should().BeTrue();
        account.PasswordHash.Should().Be("hash-of-a-new-password");
        account.SecurityStamp.Should().NotBe(stamp);
    }

    [Theory]
    [Trait("Rule", "R18")]
    [InlineData(AccountRole.Student, null)]
    [InlineData(AccountRole.Administrator, Secret)]
    public void Given_AnAccountThatIsNotStaff_When_ResettingItsPassword_Then_ReturnsNotFoundAndChangesNothing(AccountRole role, string? secret)
    {
        var account = Account.Create("x@canteen.example", "X", Hash, role, secret).Value;
        var stamp = account.SecurityStamp;

        var result = account.ResetStaffPassword("hash-of-a-new-password");

        result.Error.Code.Should().Be("Account.NotFound");
        account.PasswordHash.Should().Be(Hash);
        account.SecurityStamp.Should().Be(stamp);
    }

    [Fact]
    [Trait("Rule", "R17")]
    public void Given_AnAdministrator_When_ReplacingItsSecret_Then_StoresTheNewOneTrimmedInUpperCaseWithANewStamp()
    {
        var account = Account.Create("admin@canteen.example", "Admin", Hash, AccountRole.Administrator, Secret).Value;
        var stamp = account.SecurityStamp;

        var result = account.ReplaceTotpSecret($" {OtherSecret.ToLowerInvariant()} ");

        result.IsSuccess.Should().BeTrue();
        account.TotpSecret.Should().Be(OtherSecret);
        account.SecurityStamp.Should().NotBe(stamp);
    }

    [Fact]
    [Trait("Rule", "R17")]
    public void Given_AnAdministrator_When_ReplacingItsSecretWithTheSameOne_Then_KeepsItsStamp()
    {
        var account = Account.Create("admin@canteen.example", "Admin", Hash, AccountRole.Administrator, Secret).Value;
        var stamp = account.SecurityStamp;

        var result = account.ReplaceTotpSecret(Secret.ToLowerInvariant());

        result.IsSuccess.Should().BeTrue();
        account.SecurityStamp.Should().Be(stamp);
    }

    [Theory]
    [Trait("Rule", "R17")]
    [InlineData(null)]
    [InlineData("GEZDGNBVGY3TQOJQ")]
    public void Given_AnAdministrator_When_ReplacingItsSecretWithAnInvalidOne_Then_ReturnsTotpSecretInvalidAndKeepsTheOld(string? secret)
    {
        var account = Account.Create("admin@canteen.example", "Admin", Hash, AccountRole.Administrator, Secret).Value;
        var stamp = account.SecurityStamp;

        var result = account.ReplaceTotpSecret(secret);

        result.Error.Code.Should().Be("Account.TotpSecretInvalid");
        account.TotpSecret.Should().Be(Secret);
        account.SecurityStamp.Should().Be(stamp);
    }

    [Fact]
    [Trait("Rule", "R17")]
    public void Given_AManager_When_ReplacingItsSecret_Then_ReturnsTotpSecretNotAllowed_AndNoSecretIsFine()
    {
        var account = Account.Create("manager@canteen.example", "Manager", Hash, AccountRole.Manager).Value;

        account.ReplaceTotpSecret(Secret).Error.Code.Should().Be("Account.TotpSecretNotAllowed");
        account.ReplaceTotpSecret(null).IsSuccess.Should().BeTrue();
        account.TotpSecret.Should().BeNull();
    }

    private const string OtherSecret = "JBSWY3DPEHPK3PXPJBSWY3DPEHPK3PXP";

    [Fact]
    public void Given_EmailOfExactly254Characters_When_Creating_Then_Succeeds()
    {
        var email = new string('a', 249) + "@x.ro";

        var account = Account.Create(email, "Ana", Hash, AccountRole.Student);

        account.IsSuccess.Should().BeTrue();
        account.Value.Email.Should().HaveLength(254);
    }
}
