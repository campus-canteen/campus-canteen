using CampusCanteen.Domain.MenuItems;

namespace CampusCanteen.Domain.Tests.MenuItems;

/// <summary>Error factories that only repositories return, so no aggregate test reaches them (D13 contract).</summary>
public class MenuItemErrorsTests
{
    [Fact]
    public void Given_AnId_When_CreatingDuplicateId_Then_IsAConflictNamingTheId()
    {
        var id = Guid.Parse("01a10000-0000-7000-8000-000000000001");

        var error = MenuItemErrors.DuplicateId(id);

        error.Code.Should().Be("MenuItem.DuplicateId");
        error.Type.Should().Be(ErrorType.Conflict);
        error.Message.Should().Contain(id.ToString());
    }
}
