using CampusCanteen.Domain.Notifications;

namespace CampusCanteen.Domain.Tests.Notifications;

/// <summary>R39 (D70): what a notification holds, made only by the handlers of the changes it reports.</summary>
public class NotificationTests
{
    private static readonly DateTime Now = new(2026, 11, 2, 7, 30, 0, DateTimeKind.Utc);
    private static readonly DateOnly Day = new(2026, 11, 2);
    private static readonly Guid Student = Guid.CreateVersion7();

    [Fact]
    [Trait("Rule", "R39")]
    public void Given_ADishBack_When_Created_Then_HoldsTheDayTheDishAndItsNameUnreadAndItsEmailPending()
    {
        var dish = Guid.CreateVersion7();

        var notification = Notification.DishBack(Student, Day, dish, "Ciorbă", Now);

        notification.Id.Should().NotBeEmpty();
        notification.AccountId.Should().Be(Student);
        notification.Kind.Should().Be(NotificationKind.DishBack);
        notification.CreatedAtUtc.Should().Be(Now);
        notification.MenuDate.Should().Be(Day);
        notification.MenuItemId.Should().Be(dish);
        notification.DishName.Should().Be("Ciorbă");
        notification.OrderId.Should().BeNull();
        notification.Amount.Should().BeNull();
        notification.IsRead.Should().BeFalse();
        notification.EmailState.Should().Be(NotificationEmailState.Pending);
        notification.EmailAttempts.Should().Be(0);
    }

    [Fact]
    [Trait("Rule", "R39")]
    public void Given_AReminder_When_Created_Then_HoldsOnlyTheDay()
    {
        var notification = Notification.CutoffReminder(Student, Day, Now);

        notification.Kind.Should().Be(NotificationKind.CutoffReminder);
        notification.MenuDate.Should().Be(Day);
        notification.MenuItemId.Should().BeNull();
        notification.Amount.Should().BeNull();
    }

    [Fact]
    [Trait("Rule", "R39")]
    public void Given_ATopUp_When_Created_Then_HoldsTheAmount()
    {
        var notification = Notification.TopUpCredited(Student, 50m, Now);

        notification.Kind.Should().Be(NotificationKind.TopUpCredited);
        notification.Amount.Should().Be(50m);
        notification.MenuDate.Should().BeNull();
    }

    [Theory]
    [InlineData(null)]
    [InlineData(23.5)]
    [Trait("Rule", "R39")]
    public void Given_ANoShow_When_Created_Then_HoldsTheOrderTheDayAndTheChargeKept(double? charge)
    {
        var order = Guid.CreateVersion7();
        var kept = (decimal?)charge;

        var notification = Notification.NoShowRecorded(Student, order, Day, kept, Now);

        notification.Kind.Should().Be(NotificationKind.NoShowRecorded);
        notification.OrderId.Should().Be(order);
        notification.MenuDate.Should().Be(Day);
        notification.Amount.Should().Be(kept);
    }

    [Fact]
    [Trait("Rule", "R39")]
    public void Given_ReadOnce_When_MarkedAgain_Then_KeepsTheFirstTime()
    {
        var notification = Notification.CutoffReminder(Student, Day, Now);
        notification.MarkRead(Now.AddMinutes(1));

        notification.MarkRead(Now.AddMinutes(5));

        notification.IsRead.Should().BeTrue();
        notification.ReadAtUtc.Should().Be(Now.AddMinutes(1));
    }

    [Fact]
    public void Given_ALocalInstant_When_Creating_Then_Throws()
    {
        var local = DateTime.SpecifyKind(Now, DateTimeKind.Local);

        var create = () => Notification.CutoffReminder(Student, Day, local);

        create.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Given_ALocalInstant_When_MarkingRead_Then_Throws()
    {
        var notification = Notification.CutoffReminder(Student, Day, Now);

        var mark = () => notification.MarkRead(DateTime.SpecifyKind(Now, DateTimeKind.Unspecified));

        mark.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Given_NoStudent_When_Creating_Then_Throws()
    {
        var create = () => Notification.TopUpCredited(Guid.Empty, 10m, Now);

        create.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Given_NoDish_When_CreatingADishBack_Then_Throws()
    {
        var create = () => Notification.DishBack(Student, Day, Guid.Empty, "Ciorbă", Now);

        create.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Given_NoDishName_When_CreatingADishBack_Then_Throws(string name)
    {
        var create = () => Notification.DishBack(Student, Day, Guid.CreateVersion7(), name, Now);

        create.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Given_NoOrder_When_CreatingANoShow_Then_Throws()
    {
        var create = () => Notification.NoShowRecorded(Student, Guid.Empty, Day, null, Now);

        create.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Given_NoMoney_When_CreatingATopUp_Then_Throws(int amount)
    {
        var create = () => Notification.TopUpCredited(Student, amount, Now);

        create.Should().Throw<ArgumentOutOfRangeException>();
    }
}
