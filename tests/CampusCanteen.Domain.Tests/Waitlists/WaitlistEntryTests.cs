using CampusCanteen.Domain.Waitlists;

namespace CampusCanteen.Domain.Tests.Waitlists;

/// <summary>R41 (D70): the shape of a waitlist entry; whether the dish is sold out is the handler's.</summary>
public class WaitlistEntryTests
{
    private static readonly DateTime Now = new(2026, 11, 2, 7, 30, 0, DateTimeKind.Utc);
    private static readonly DateOnly Day = new(2026, 11, 2);

    [Fact]
    [Trait("Rule", "R41")]
    public void Given_AStudentADayAndADish_When_Joining_Then_MakesTheEntry()
    {
        var student = Guid.CreateVersion7();
        var dish = Guid.CreateVersion7();

        var entry = WaitlistEntry.Join(student, Day, dish, Now).Value;

        entry.Id.Should().NotBeEmpty();
        entry.StudentId.Should().Be(student);
        entry.MenuDate.Should().Be(Day);
        entry.MenuItemId.Should().Be(dish);
        entry.CreatedAtUtc.Should().Be(Now);
    }

    [Theory]
    [MemberData(nameof(MissingValues))]
    [Trait("Rule", "R41")]
    public void Given_AMissingValue_When_Joining_Then_ReturnsItsError(Guid student, DateOnly day, Guid dish, string code)
    {
        var result = WaitlistEntry.Join(student, day, dish, Now);

        result.Error.Code.Should().Be(code);
    }

    [Fact]
    public void Given_ALocalInstant_When_Joining_Then_Throws()
    {
        var join = () => WaitlistEntry.Join(Guid.CreateVersion7(), Day, Guid.CreateVersion7(), DateTime.SpecifyKind(Now, DateTimeKind.Local));

        join.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Given_TheConflict_When_Read_Then_IsNotSoldOut()
    {
        WaitlistErrors.NotSoldOut.Code.Should().Be("Waitlist.NotSoldOut");
        WaitlistErrors.NotSoldOut.Type.Should().Be(ErrorType.Conflict);
    }

    public static TheoryData<Guid, DateOnly, Guid, string> MissingValues() => new()
    {
        { Guid.Empty, Day, Guid.CreateVersion7(), "Waitlist.StudentRequired" },
        { Guid.CreateVersion7(), default, Guid.CreateVersion7(), "Waitlist.MenuDateRequired" },
        { Guid.CreateVersion7(), Day, Guid.Empty, "Waitlist.MenuItemRequired" },
    };
}
