using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Audit;

namespace CampusCanteen.Domain.Tests.Audit;

public class AuditEntryTests
{
    private static readonly Guid Manager = Guid.CreateVersion7();
    private static readonly Guid Dish = Guid.CreateVersion7();
    private static readonly DateTime Now = new(2026, 11, 2, 7, 30, 0, DateTimeKind.Utc);

    [Fact]
    [Trait("Rule", "R45")]
    public void Given_AnAction_When_Recording_Then_KeepsWhoWhatWhenAndItsValues()
    {
        var entry = AuditEntry.Record(
            new NewAuditEntry(Manager, AuditAction.DishChanged, Dish) { TargetLabel = "Tomato soup", Amount = 13m, PreviousAmount = 12.5m },
            Now);

        entry.Id.Should().NotBeEmpty();
        entry.AtUtc.Should().Be(Now);
        entry.ActorId.Should().Be(Manager);
        entry.Action.Should().Be(AuditAction.DishChanged);
        entry.TargetId.Should().Be(Dish);
        entry.TargetLabel.Should().Be("Tomato soup");
        entry.Amount.Should().Be(13m);
        entry.PreviousAmount.Should().Be(12.5m);
        entry.Role.Should().BeNull();
        entry.IsActive.Should().BeNull();
    }

    [Fact]
    [Trait("Rule", "R45")]
    public void Given_AStaffChange_When_Recording_Then_KeepsTheRoleAndState()
    {
        var entry = AuditEntry.Record(
            new NewAuditEntry(Manager, AuditAction.StaffChanged, Dish) { Role = AccountRole.CounterStaff, IsActive = false },
            Now);

        entry.Role.Should().Be(AccountRole.CounterStaff);
        entry.IsActive.Should().BeFalse();
        entry.TargetLabel.Should().BeNull();
    }

    [Theory]
    [Trait("Rule", "R45")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_NoLabel_When_Recording_Then_TheLabelIsNull(string? label)
    {
        var entry = AuditEntry.Record(new NewAuditEntry(Manager, AuditAction.DishDeleted, Dish) { TargetLabel = label }, Now);

        entry.TargetLabel.Should().BeNull();
    }

    [Theory]
    [Trait("Rule", "R45")]
    [InlineData(200, 200)]
    [InlineData(201, 200)]
    public void Given_ALongLabel_When_Recording_Then_KeepsAtMostTheMaximum(int length, int kept)
    {
        var entry = AuditEntry.Record(
            new NewAuditEntry(Manager, AuditAction.DishCreated, Dish) { TargetLabel = " " + new string('x', length) + " " },
            Now);

        entry.TargetLabel.Should().HaveLength(kept);
    }

    [Fact]
    public void Given_TwoActions_When_Recording_Then_EachHasItsOwnId()
    {
        var first = AuditEntry.Record(new NewAuditEntry(Manager, AuditAction.MenuPublished, Dish), Now);
        var second = AuditEntry.Record(new NewAuditEntry(Manager, AuditAction.MenuPublished, Dish), Now);

        second.Id.Should().NotBe(first.Id);
    }

    [Fact]
    public void Given_NoEntry_When_Recording_Then_Throws()
    {
        var act = () => AuditEntry.Record(null!, Now);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Given_NoActor_When_Recording_Then_Throws()
    {
        var act = () => AuditEntry.Record(new NewAuditEntry(Guid.Empty, AuditAction.DishCreated, Dish), Now);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Given_AnActionNotOnTheList_When_Recording_Then_Throws()
    {
        var act = () => AuditEntry.Record(new NewAuditEntry(Manager, (AuditAction)99, Dish), Now);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Given_ALocalInstant_When_Recording_Then_Throws()
    {
        var act = () => AuditEntry.Record(new NewAuditEntry(Manager, AuditAction.DishCreated, Dish), DateTime.SpecifyKind(Now, DateTimeKind.Local));

        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData(AuditAction.DishCreated, 0)]
    [InlineData(AuditAction.DishChanged, 1)]
    [InlineData(AuditAction.DishDeactivated, 2)]
    [InlineData(AuditAction.DishReactivated, 3)]
    [InlineData(AuditAction.DishDeleted, 4)]
    [InlineData(AuditAction.MenuPublished, 5)]
    [InlineData(AuditAction.MenuChanged, 6)]
    [InlineData(AuditAction.MenuDeleted, 7)]
    [InlineData(AuditAction.StaffCreated, 8)]
    [InlineData(AuditAction.StaffChanged, 9)]
    [InlineData(AuditAction.StaffPasswordReset, 10)]
    [InlineData(AuditAction.StudentDeactivated, 11)]
    [InlineData(AuditAction.StudentReactivated, 12)]
    [InlineData(AuditAction.WalletToppedUp, 13)]
    [InlineData(AuditAction.WalletPaidOut, 14)]
    public void Given_AnAction_When_Stored_Then_ItsNumberNeverChanges(AuditAction action, int number)
    {
        var stored = (int)action;

        stored.Should().Be(number);
    }
}
