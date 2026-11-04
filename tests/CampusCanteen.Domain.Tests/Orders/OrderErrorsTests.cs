using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Domain.Tests.Orders;

/// <summary>Error factories that only repositories return, so no aggregate test reaches them (D13 contract).</summary>
public class OrderErrorsTests
{
    [Fact]
    public void Given_AnId_When_CreatingDuplicateId_Then_IsAConflictNamingTheId()
    {
        var id = Guid.Parse("01a10000-0000-7000-8000-000000000001");

        var error = OrderErrors.DuplicateId(id);

        error.Code.Should().Be("Order.DuplicateId");
        error.Type.Should().Be(ErrorType.Conflict);
        error.Message.Should().Contain(id.ToString());
    }

    [Fact]
    public void Given_AnId_When_CreatingNotFound_Then_IsANotFoundNamingTheId()
    {
        var id = Guid.Parse("01a10000-0000-7000-8000-000000000001");

        var error = OrderErrors.NotFound(id);

        error.Code.Should().Be("Order.NotFound");
        error.Type.Should().Be(ErrorType.NotFound);
        error.Message.Should().Contain(id.ToString());
    }
}
