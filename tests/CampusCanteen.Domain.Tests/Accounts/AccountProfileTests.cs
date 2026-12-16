using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Domain.Tests.Accounts;

/// <summary>R36 (D68): what a person changes on their own profile, and R18 widened to students.</summary>
public class AccountProfileTests
{
    private const string Hash = "hash-of-a-password";

    private static Account Student() => Account.Create("ana@info.uaic.ro", "Ana Pop", Hash, AccountRole.Student).Value;

    private static Account Manager() => Account.Create("manager@canteen.example", "Mara", Hash, AccountRole.Manager).Value;

    [Fact]
    [Trait("Rule", "R36")]
    public void Given_ANewAccount_When_Created_Then_HasNoLanguageAndHidesNothing()
    {
        var account = Student();

        account.PreferredLanguage.Should().BeNull();
        account.HiddenAllergens.Should().Be(Allergens.None);
    }

    [Fact]
    [Trait("Rule", "R36")]
    public void Given_EveryField_When_ChangingProfile_Then_StoresTheTrimmedNameTheLowerCaseLanguageAndTheAllergens()
    {
        var account = Student();

        var result = account.ChangeProfile(new ProfileChange("  Ana Maria  ", " RO ", Allergens.Milk | Allergens.Nuts));

        result.IsSuccess.Should().BeTrue();
        account.Name.Should().Be("Ana Maria");
        account.PreferredLanguage.Should().Be("ro");
        account.HiddenAllergens.Should().Be(Allergens.Milk | Allergens.Nuts);
    }

    [Fact]
    [Trait("Rule", "R36")]
    public void Given_NoFields_When_ChangingProfile_Then_KeepsEverything()
    {
        var account = Student();
        account.ChangeProfile(new ProfileChange("Ana Maria", "fr", Allergens.Eggs));

        var result = account.ChangeProfile(new ProfileChange(null, null, null));

        result.IsSuccess.Should().BeTrue();
        account.Name.Should().Be("Ana Maria");
        account.PreferredLanguage.Should().Be("fr");
        account.HiddenAllergens.Should().Be(Allergens.Eggs);
    }

    [Fact]
    [Trait("Rule", "R36")]
    public void Given_NoAllergens_When_ChangingProfile_Then_HidesNone()
    {
        var account = Student();
        account.ChangeProfile(new ProfileChange(null, null, Allergens.Eggs));

        account.ChangeProfile(new ProfileChange(null, null, Allergens.None));

        account.HiddenAllergens.Should().Be(Allergens.None);
    }

    [Theory]
    [Trait("Rule", "R36")]
    [InlineData("", "Account.NameRequired")]
    [InlineData("   ", "Account.NameRequired")]
    public void Given_ABlankName_When_ChangingProfile_Then_ReturnsNameRequiredAndChangesNothing(string name, string code)
    {
        var account = Student();

        var result = account.ChangeProfile(new ProfileChange(name, "ro", Allergens.Milk));

        result.Error.Code.Should().Be(code);
        account.Name.Should().Be("Ana Pop");
        account.PreferredLanguage.Should().BeNull();
        account.HiddenAllergens.Should().Be(Allergens.None);
    }

    [Fact]
    [Trait("Rule", "R36")]
    public void Given_ANameOf100_When_ChangingProfile_Then_KeepsItAndRefuses101()
    {
        var account = Student();

        account.ChangeProfile(new ProfileChange(new string('a', 100), null, null)).IsSuccess.Should().BeTrue();
        account.ChangeProfile(new ProfileChange(new string('b', 101), null, null)).Error.Code.Should().Be("Account.NameTooLong");
        account.Name.Should().Be(new string('a', 100));
    }

    [Theory]
    [Trait("Rule", "R36")]
    [InlineData("de")]
    [InlineData("")]
    [InlineData("english")]
    public void Given_ALanguageTheAppDoesNotSpeak_When_ChangingProfile_Then_ReturnsLanguageInvalidAndChangesNothing(string language)
    {
        var account = Student();

        var result = account.ChangeProfile(new ProfileChange("Ana Maria", language, null));

        result.Error.Code.Should().Be("Account.LanguageInvalid");
        account.Name.Should().Be("Ana Pop");
    }

    [Fact]
    [Trait("Rule", "R36")]
    public void Given_FlagsOutsideTheList_When_ChangingProfile_Then_ReturnsAllergensInvalid()
    {
        var account = Student();

        var result = account.ChangeProfile(new ProfileChange(null, null, (Allergens)(1 << 20)));

        result.Error.Code.Should().Be("Account.AllergensInvalid");
        account.HiddenAllergens.Should().Be(Allergens.None);
    }

    [Fact]
    [Trait("Rule", "R36")]
    public void Given_StaffHidingAllergens_When_ChangingProfile_Then_ReturnsAllergensStudentsOnly()
    {
        var account = Manager();

        var result = account.ChangeProfile(new ProfileChange("Mara Ionescu", "ro", Allergens.Milk));

        result.Error.Code.Should().Be("Account.AllergensStudentsOnly");
        account.Name.Should().Be("Mara");
    }

    [Fact]
    [Trait("Rule", "R36")]
    public void Given_StaffWithNoAllergens_When_ChangingProfile_Then_ChangesTheRest()
    {
        var account = Manager();

        var result = account.ChangeProfile(new ProfileChange("Mara Ionescu", "fr", Allergens.None));

        result.IsSuccess.Should().BeTrue();
        account.Name.Should().Be("Mara Ionescu");
        account.PreferredLanguage.Should().Be("fr");
    }

    [Theory]
    [Trait("Decision", "D68")]
    [InlineData(null, "ro", "ro")]
    [InlineData("fr", "ro", "fr")]
    [InlineData("fr", null, "fr")]
    [InlineData(null, null, null)]
    public void Given_AStoredAndARequestedLanguage_When_PickingTheEmailsLanguage_Then_TheStoredOneWins(
        string? stored, string? requested, string? expected)
    {
        var account = Student();
        account.ChangeProfile(new ProfileChange(null, stored, null));

        account.EmailLanguage(requested).Should().Be(expected);
    }

    [Fact]
    [Trait("Rule", "R18")]
    public void Given_AStudent_When_DeactivatingAndReactivating_Then_FollowsEachChange()
    {
        var account = Student();

        account.SetStudentActive(false).IsSuccess.Should().BeTrue();
        account.IsActive.Should().BeFalse();
        account.SetStudentActive(true).IsSuccess.Should().BeTrue();
        account.IsActive.Should().BeTrue();
    }

    [Theory]
    [Trait("Rule", "R18")]
    [InlineData(AccountRole.Manager)]
    [InlineData(AccountRole.CounterStaff)]
    public void Given_Staff_When_SettingStudentActive_Then_ReturnsNotFoundAndChangesNothing(AccountRole role)
    {
        var account = Account.Create("staff@canteen.example", "Staff", Hash, role).Value;

        var result = account.SetStudentActive(false);

        result.Error.Code.Should().Be("Account.NotFound");
        account.IsActive.Should().BeTrue();
    }

    [Fact]
    public void Given_NoChange_When_ChangingProfile_Then_Throws()
    {
        var act = () => Student().ChangeProfile(null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    [Trait("Rule", "R36")]
    public void Given_ALanguage_When_ChangingItToAnother_Then_StoresTheNewOne()
    {
        var account = Student();
        account.ChangeProfile(new ProfileChange(null, "fr", null));

        account.ChangeProfile(new ProfileChange(null, "ro", null));

        account.PreferredLanguage.Should().Be("ro");
    }
}
