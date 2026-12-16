using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Domain.Tests.Orders;

[Trait("Rule", "R38")]
public class StudentSpendingTests
{
    [Fact]
    public void Given_NothingPaid_When_ReadingNone_Then_HasNoMonthAndNoDish()
    {
        var none = StudentSpending.None;

        none.Months.Should().BeEmpty();
        none.TopDishes.Should().BeEmpty();
    }
}
