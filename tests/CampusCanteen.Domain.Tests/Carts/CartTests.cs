using CampusCanteen.Domain.Carts;

namespace CampusCanteen.Domain.Tests.Carts;

public class CartTests
{
    private static readonly DateOnly Monday = new(2026, 11, 2);
    private static readonly DateTime Now = new(2026, 11, 2, 7, 30, 0, DateTimeKind.Utc);
    private static readonly TimeOnly Noon = new(12, 0);
    private static readonly Guid StudentId = Guid.Parse("01a10000-0000-7000-8000-000000000001");
    private static readonly Guid Soup = Guid.Parse("01a10000-0000-7000-8000-000000000002");
    private static readonly Guid Pasta = Guid.Parse("01a10000-0000-7000-8000-000000000003");

    [Fact]
    [Trait("Rule", "R28")]
    public void Given_AValidCart_When_Creating_Then_KeepsTheLinesTheWindowAndTheTime()
    {
        var result = Cart.Create(StudentId, Monday, Noon, [new(Soup, 2)], Now);

        result.Value.Id.Should().NotBeEmpty();
        result.Value.StudentId.Should().Be(StudentId);
        result.Value.MenuDate.Should().Be(Monday);
        result.Value.PickupStart.Should().Be(Noon);
        result.Value.UpdatedAtUtc.Should().Be(Now);
        result.Value.Lines.Should().Equal(new CartLine(Soup, 2));
    }

    [Fact]
    [Trait("Rule", "R28")]
    public void Given_OnlyAWindow_When_Creating_Then_IsACartWithNoLines()
    {
        var result = Cart.Create(StudentId, Monday, Noon, [], Now);

        result.Value.Lines.Should().BeEmpty();
        result.Value.PickupStart.Should().Be(Noon);
    }

    [Fact]
    public void Given_NoStudent_When_Creating_Then_ReturnsStudentRequired()
    {
        var result = Cart.Create(Guid.Empty, Monday, null, [new(Soup, 1)], Now);

        result.Error.Code.Should().Be("Cart.StudentRequired");
    }

    [Fact]
    public void Given_NoDate_When_Creating_Then_ReturnsMenuDateRequired()
    {
        var result = Cart.Create(StudentId, default, null, [new(Soup, 1)], Now);

        result.Error.Code.Should().Be("Cart.MenuDateRequired");
    }

    [Fact]
    [Trait("Rule", "R28")]
    public void Given_ALineWithNoDish_When_Creating_Then_ReturnsMenuItemRequired()
    {
        var result = Cart.Create(StudentId, Monday, null, [new(Guid.Empty, 1)], Now);

        result.Error.Code.Should().Be("Cart.MenuItemRequired");
    }

    [Fact]
    public void Given_ANullLine_When_Creating_Then_ReturnsMenuItemRequired()
    {
        var result = Cart.Create(StudentId, Monday, null, [null!], Now);

        result.Error.Code.Should().Be("Cart.MenuItemRequired");
    }

    [Theory]
    [Trait("Rule", "R28")]
    [InlineData(0)]
    [InlineData(-1)]
    public void Given_AQuantityBelowOne_When_Creating_Then_ReturnsInvalidQuantity(int quantity)
    {
        var result = Cart.Create(StudentId, Monday, null, [new(Soup, quantity)], Now);

        result.Error.Code.Should().Be("Cart.InvalidQuantity");
    }

    [Fact]
    [Trait("Rule", "R28")]
    public void Given_ADishTwice_When_Creating_Then_ReturnsDuplicateLine()
    {
        var result = Cart.Create(StudentId, Monday, null, [new(Soup, 1), new(Soup, 2)], Now);

        result.Error.Code.Should().Be("Cart.DuplicateLine");
    }

    [Fact]
    public void Given_NoTime_When_Creating_Then_ReturnsUpdatedAtRequired()
    {
        var result = Cart.Create(StudentId, Monday, null, [new(Soup, 1)], default);

        result.Error.Code.Should().Be("Cart.UpdatedAtRequired");
    }

    [Fact]
    public void Given_ALocalTime_When_Creating_Then_Throws()
    {
        var local = DateTime.SpecifyKind(Now, DateTimeKind.Local);

        var act = () => Cart.Create(StudentId, Monday, null, [new(Soup, 1)], local);

        act.Should().Throw<ArgumentException>().WithParameterName("updatedAtUtc");
    }

    [Fact]
    [Trait("Rule", "R28")]
    public void Given_ACart_When_Replacing_Then_TakesTheNewLinesWindowAndTime()
    {
        var cart = Cart.Create(StudentId, Monday, Noon, [new(Soup, 2)], Now).Value;
        var later = Now.AddMinutes(1);

        var result = cart.Replace([new(Pasta, 1)], null, later);

        result.IsSuccess.Should().BeTrue();
        cart.Lines.Should().Equal(new CartLine(Pasta, 1));
        cart.PickupStart.Should().BeNull();
        cart.UpdatedAtUtc.Should().Be(later);
    }

    [Fact]
    [Trait("Rule", "R28")]
    public void Given_InvalidLines_When_Replacing_Then_ReturnsTheErrorAndKeepsTheCart()
    {
        var cart = Cart.Create(StudentId, Monday, Noon, [new(Soup, 2)], Now).Value;

        var result = cart.Replace([new(Pasta, 0)], null, Now.AddMinutes(1));

        result.Error.Code.Should().Be("Cart.InvalidQuantity");
        cart.Lines.Should().Equal(new CartLine(Soup, 2));
        cart.PickupStart.Should().Be(Noon);
        cart.UpdatedAtUtc.Should().Be(Now);
    }

    [Fact]
    public void Given_NoTime_When_Replacing_Then_ReturnsUpdatedAtRequiredAndKeepsTheCart()
    {
        var cart = Cart.Create(StudentId, Monday, Noon, [new(Soup, 2)], Now).Value;

        var result = cart.Replace([new(Pasta, 1)], null, default);

        result.Error.Code.Should().Be("Cart.UpdatedAtRequired");
        cart.Lines.Should().Equal(new CartLine(Soup, 2));
    }

    [Fact]
    public void Given_ValidRequest_When_CheckingCanSave_Then_Succeeds()
    {
        var result = Cart.CanSave(StudentId, Monday, [new(Soup, 1)]);

        result.IsSuccess.Should().BeTrue();
    }

    public static TheoryData<TimeOnly?, CartLine[], bool> EmptyCases => new()
    {
        { null, [], true },
        { Noon, [], false },
        { null, [new CartLine(Soup, 1)], false },
    };

    [Theory]
    [MemberData(nameof(EmptyCases))]
    public void Given_AWindowAndLines_When_CheckingIsEmpty_Then_IsEmptyOnlyWithNeither(TimeOnly? window, CartLine[] lines, bool expected)
    {
        var empty = Cart.IsEmpty(window, lines);

        empty.Should().Be(expected);
    }

    [Fact]
    public void Given_TheNotFoundError_When_Reading_Then_IsANotFound()
    {
        var error = CartErrors.NotFound;

        error.Code.Should().Be("Cart.NotFound");
        error.Type.Should().Be(ErrorType.NotFound);
    }
}
