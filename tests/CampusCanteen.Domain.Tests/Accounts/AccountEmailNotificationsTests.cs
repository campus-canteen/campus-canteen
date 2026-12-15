using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Notifications;

namespace CampusCanteen.Domain.Tests.Accounts;

/// <summary>R40 (D70): the kinds of notification a student also wants by email, off by default.</summary>
public class AccountEmailNotificationsTests
{
    private const string Hash = "hash-of-a-password";

    private static Account Student() => Account.Create("ana@info.uaic.ro", "Ana Pop", Hash, AccountRole.Student).Value;

    private static Account Counter() => Account.Create("counter@canteen.example", "Dan", Hash, AccountRole.CounterStaff).Value;

    [Fact]
    [Trait("Rule", "R40")]
    public void Given_ANewStudent_When_Created_Then_WantsNoEmail()
    {
        var account = Student();

        account.EmailNotifications.Should().Be(NotificationKind.None);
        account.WantsEmail(NotificationKind.DishBack).Should().BeFalse();
    }

    [Fact]
    [Trait("Rule", "R40")]
    public void Given_AStudent_When_ChoosingKinds_Then_WantsExactlyThose()
    {
        var account = Student();

        var result = account.ChangeProfile(new ProfileChange(null, null, null, NotificationKind.DishBack | NotificationKind.CutoffReminder));

        result.IsSuccess.Should().BeTrue();
        account.WantsEmail(NotificationKind.CutoffReminder).Should().BeTrue();
        account.WantsEmail(NotificationKind.TopUpCredited).Should().BeFalse();
        account.WantsEmail(NotificationKind.None).Should().BeFalse();
    }

    [Fact]
    [Trait("Rule", "R40")]
    public void Given_ChoicesLeftOut_When_ChangingProfile_Then_KeepsThem()
    {
        var account = Student();
        account.ChangeProfile(new ProfileChange(null, null, null, NotificationKind.TopUpCredited));

        account.ChangeProfile(new ProfileChange("Ana Maria", null, null));

        account.EmailNotifications.Should().Be(NotificationKind.TopUpCredited);
    }

    [Fact]
    [Trait("Rule", "R40")]
    public void Given_Staff_When_ChoosingAKind_Then_ReturnsStudentsOnlyAndChangesNothing()
    {
        var account = Counter();

        var result = account.ChangeProfile(new ProfileChange("Dan Pop", null, null, NotificationKind.DishBack));

        result.Error.Code.Should().Be("Account.EmailNotificationsStudentsOnly");
        account.Name.Should().Be("Dan");
    }

    [Fact]
    [Trait("Rule", "R40")]
    public void Given_Staff_When_ChoosingNone_Then_Succeeds()
    {
        var result = Counter().ChangeProfile(new ProfileChange(null, null, null, NotificationKind.None));

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    [Trait("Rule", "R40")]
    public void Given_ABitThatIsNoKind_When_Choosing_Then_ReturnsInvalid()
    {
        var result = Student().ChangeProfile(new ProfileChange(null, null, null, (NotificationKind)64));

        result.Error.Code.Should().Be("Account.EmailNotificationsInvalid");
    }

    [Fact]
    [Trait("Rule", "R40")]
    public void Given_AWrongAllergenAndAWrongKind_When_ChangingProfile_Then_TheAllergenIsReportedFirst()
    {
        var result = Counter().ChangeProfile(new ProfileChange(null, null, CampusCanteen.Domain.MenuItems.Allergens.Milk, NotificationKind.DishBack));

        result.Error.Code.Should().Be("Account.AllergensStudentsOnly");
    }
}
