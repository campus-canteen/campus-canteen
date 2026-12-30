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

    [Fact]
    [Trait("Rule", "R39")]
    public void Given_MoneyMovedAtTheCounter_When_Created_Then_HoldsWhichWayAndTheAmount()
    {
        var added = Notification.CounterTopUp(Student, 20m, Now);
        var paidOut = Notification.CounterPayOut(Student, 35.50m, Now);

        (added.Kind, added.Amount).Should().Be((NotificationKind.CounterTopUp, 20m));
        (paidOut.Kind, paidOut.Amount).Should().Be((NotificationKind.CounterPayOut, 35.50m));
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

    [Fact]
    [Trait("Rule", "R40")]
    public void Given_APendingEmail_When_Sent_Then_IsSent()
    {
        var notification = Notification.CutoffReminder(Student, Day, Now);

        notification.EmailSent();

        notification.EmailState.Should().Be(NotificationEmailState.Sent);
    }

    [Fact]
    [Trait("Rule", "R40")]
    public void Given_APendingEmail_When_NotWanted_Then_IsNotWanted()
    {
        var notification = Notification.CutoffReminder(Student, Day, Now);

        notification.EmailNotWanted();

        notification.EmailState.Should().Be(NotificationEmailState.NotWanted);
    }

    [Fact]
    [Trait("Rule", "R40")]
    public void Given_ThreeAttempts_When_TheSecondFails_Then_StaysPendingWithTwoAttempts()
    {
        var notification = Notification.CutoffReminder(Student, Day, Now);
        notification.EmailFailed(3);

        notification.EmailFailed(3);

        notification.EmailState.Should().Be(NotificationEmailState.Pending);
        notification.EmailAttempts.Should().Be(2);
    }

    [Fact]
    [Trait("Rule", "R40")]
    public void Given_ThreeAttempts_When_TheThirdFails_Then_IsFailed()
    {
        var notification = Notification.CutoffReminder(Student, Day, Now);
        notification.EmailFailed(3);
        notification.EmailFailed(3);

        notification.EmailFailed(3);

        notification.EmailState.Should().Be(NotificationEmailState.Failed);
        notification.EmailAttempts.Should().Be(3);
    }

    [Fact]
    public void Given_AnEmailAlreadySent_When_ChangingItAgain_Then_Throws()
    {
        var notification = Notification.CutoffReminder(Student, Day, Now);
        notification.EmailSent();

        var again = () => notification.EmailNotWanted();

        again.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Given_NoAttemptAllowed_When_Failing_Then_Throws()
    {
        var notification = Notification.CutoffReminder(Student, Day, Now);

        var fail = () => notification.EmailFailed(0);

        fail.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Given_AnEmailAlreadySent_When_SendingItAgain_Then_Throws()
    {
        var notification = Notification.CutoffReminder(Student, Day, Now);
        notification.EmailSent();

        var again = () => notification.EmailSent();

        again.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Given_AnEmailAlreadySent_When_FailingIt_Then_ThrowsAndCountsNoAttempt()
    {
        var notification = Notification.CutoffReminder(Student, Day, Now);
        notification.EmailSent();

        var fail = () => notification.EmailFailed(3);

        fail.Should().Throw<InvalidOperationException>();
        notification.EmailAttempts.Should().Be(0);
    }
}
