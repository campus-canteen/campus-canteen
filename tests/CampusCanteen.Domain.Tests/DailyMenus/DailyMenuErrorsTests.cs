using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Domain.Tests.DailyMenus;

/// <summary>Error factories that only repositories return, so no aggregate test reaches them (D13 contract).</summary>
public class DailyMenuErrorsTests
{
    [Fact]
    public void Given_AnId_When_CreatingDuplicateId_Then_IsAConflictNamingTheId()
    {
        var id = Guid.Parse("01a10000-0000-7000-8000-000000000001");

        var error = DailyMenuErrors.DuplicateId(id);

        error.Code.Should().Be("DailyMenu.DuplicateId");
        error.Type.Should().Be(ErrorType.Conflict);
        error.Message.Should().Contain(id.ToString());
    }
}
