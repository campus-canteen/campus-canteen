using System.Globalization;

using CampusCanteen.Api.Features.Orders.GetMySpending;
using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Api.Tests.Features.Orders.GetMySpending;

[Trait("Rule", "R38")]
public sealed class GetMySpendingHandlerTests
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    private readonly Guid _studentId = Guid.CreateVersion7();

    [Fact]
    public async Task Given_AValidPeriod_When_Reading_Then_AsksForThatStudentsPeriodAndTheTopFiveDishes()
    {
        var to = Monday.AddDays(6);
        var reader = new FakeStudentSpendingReader();
        var handler = new GetMySpendingHandler(reader);

        var result = await handler.HandleAsync(new GetMySpendingQuery(_studentId, Monday, to), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        reader.LastRequest.Should().Be((_studentId, Monday, to, 5));
    }

    [Theory]
    [InlineData(null, "2026-11-02")]
    [InlineData("2026-11-02", null)]
    [InlineData(null, null)]
    public async Task Given_MissingDate_When_Reading_Then_ReturnsPeriodRequiredAndAsksNothing(string? fromText, string? toText)
    {
        DateOnly? from = fromText is null ? null : Day(fromText);
        DateOnly? to = toText is null ? null : Day(toText);
        var reader = new FakeStudentSpendingReader();
        var handler = new GetMySpendingHandler(reader);

        var result = await handler.HandleAsync(new GetMySpendingQuery(_studentId, from, to), CancellationToken.None);

        result.Error.Code.Should().Be("Spending.PeriodRequired");
        reader.LastRequest.Should().BeNull();
    }

    [Fact]
    public async Task Given_FromAfterTo_When_Reading_Then_ReturnsInvalidPeriodAndAsksNothing()
    {
        var reader = new FakeStudentSpendingReader();
        var handler = new GetMySpendingHandler(reader);

        var result = await handler.HandleAsync(new GetMySpendingQuery(_studentId, Monday.AddDays(1), Monday), CancellationToken.None);

        result.Error.Code.Should().Be("Spending.InvalidPeriod");
        reader.LastRequest.Should().BeNull();
    }

    [Theory]
    [InlineData("2026-11-02")]
    [InlineData("2028-01-01")]
    public async Task Given_Exactly366Days_When_Reading_Then_Succeeds(string fromText)
    {
        var from = Day(fromText);
        var to = from.AddDays(365);
        var reader = new FakeStudentSpendingReader();
        var handler = new GetMySpendingHandler(reader);

        var result = await handler.HandleAsync(new GetMySpendingQuery(_studentId, from, to), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        reader.LastRequest.Should().Be((_studentId, from, to, 5));
    }

    [Theory]
    [InlineData("2026-11-02")]
    [InlineData("2028-01-01")]
    public async Task Given_MoreThan366Days_When_Reading_Then_ReturnsPeriodTooLongAndAsksNothing(string fromText)
    {
        var from = Day(fromText);
        var reader = new FakeStudentSpendingReader();
        var handler = new GetMySpendingHandler(reader);

        var result = await handler.HandleAsync(new GetMySpendingQuery(_studentId, from, from.AddDays(366)), CancellationToken.None);

        result.Error.Code.Should().Be("Spending.PeriodTooLong");
        reader.LastRequest.Should().BeNull();
    }

    [Theory]
    [InlineData("2026-11-02", "2026-11-02", "2026-11")]
    [InlineData("2026-11-05", "2026-11-25", "2026-11")]
    [InlineData("2027-02-01", "2027-02-28", "2027-02")]
    [InlineData("2026-11-30", "2026-12-01", "2026-11,2026-12")]
    [InlineData("2026-11-15", "2027-02-10", "2026-11,2026-12,2027-01,2027-02")]
    [InlineData("2028-01-01", "2028-12-31", "2028-01,2028-02,2028-03,2028-04,2028-05,2028-06,2028-07,2028-08,2028-09,2028-10,2028-11,2028-12")]
    [InlineData("9999-11-30", "9999-12-31", "9999-11,9999-12")]
    public async Task Given_APeriod_When_Reading_Then_ListsEveryMonthItTouchesOldestFirst(string fromText, string toText, string expectedMonths)
    {
        var handler = new GetMySpendingHandler(new FakeStudentSpendingReader());

        var result = await handler.HandleAsync(new GetMySpendingQuery(_studentId, Day(fromText), Day(toText)), CancellationToken.None);

        result.Value.Months.Select(month => month.Month).Should().Equal(expectedMonths.Split(','));
    }

    [Fact]
    public async Task Given_PaidMonthsAcrossAYearChange_When_Reading_Then_GivesEachMonthItsMoneyByMethodAndZerosTheOthers()
    {
        var from = new DateOnly(2026, 11, 15);
        var to = new DateOnly(2027, 2, 10);
        var paid = new StudentSpending(
            [new SpendingMonthRow(2026, 11, 27.25m, 12.50m, 2), new SpendingMonthRow(2027, 1, 0m, 30m, 3)],
            []);
        var handler = new GetMySpendingHandler(new FakeStudentSpendingReader(paid));

        var result = await handler.HandleAsync(new GetMySpendingQuery(_studentId, from, to), CancellationToken.None);

        result.Value.From.Should().Be(from);
        result.Value.To.Should().Be(to);
        result.Value.Months.Should().Equal(
            new GetMySpendingMonthResponse("2026-11", 39.75m, 27.25m, 12.50m, 2),
            new GetMySpendingMonthResponse("2026-12", 0m, 0m, 0m, 0),
            new GetMySpendingMonthResponse("2027-01", 30m, 0m, 30m, 3),
            new GetMySpendingMonthResponse("2027-02", 0m, 0m, 0m, 0));
    }

    [Fact]
    public async Task Given_PaidMonths_When_Reading_Then_TotalsAreTheSumsOfTheMonths()
    {
        var paid = new StudentSpending(
            [
                new SpendingMonthRow(2026, 11, 27.25m, 12.50m, 2),
                new SpendingMonthRow(2026, 12, 12.50m, 0m, 1),
                new SpendingMonthRow(2027, 1, 0m, 7.25m, 1),
            ],
            []);
        var handler = new GetMySpendingHandler(new FakeStudentSpendingReader(paid));

        var result = await handler.HandleAsync(
            new GetMySpendingQuery(_studentId, new DateOnly(2026, 11, 1), new DateOnly(2027, 1, 31)), CancellationToken.None);

        result.Value.Should().BeEquivalentTo(new { Total = 59.50m, Wallet = 39.75m, AtCounter = 19.75m, Orders = 4 });
    }

    [Fact]
    public async Task Given_TopDishesWithOneNoLongerOffered_When_Reading_Then_KeepsTheReadersOrderAndTheMissingName()
    {
        var soup = new SpendingDishRow(Guid.CreateVersion7(), "Soup", 2, 20m);
        var gone = new SpendingDishRow(Guid.CreateVersion7(), null, 1, 7.25m);
        var stew = new SpendingDishRow(Guid.CreateVersion7(), "Stew", 2, 25m);
        var paid = new StudentSpending([new SpendingMonthRow(2026, 11, 52.25m, 0m, 3)], [soup, gone, stew]);
        var handler = new GetMySpendingHandler(new FakeStudentSpendingReader(paid));

        var result = await handler.HandleAsync(new GetMySpendingQuery(_studentId, Monday, Monday.AddDays(6)), CancellationToken.None);

        result.Value.TopDishes.Should().Equal(
            new GetMySpendingDishResponse(soup.MenuItemId, "Soup", 2, 20m),
            new GetMySpendingDishResponse(gone.MenuItemId, null, 1, 7.25m),
            new GetMySpendingDishResponse(stew.MenuItemId, "Stew", 2, 25m));
    }

    [Fact]
    public async Task Given_NothingPaid_When_Reading_Then_GivesEveryMonthAsZerosAndNoDish()
    {
        var handler = new GetMySpendingHandler(new FakeStudentSpendingReader());

        var result = await handler.HandleAsync(
            new GetMySpendingQuery(_studentId, Monday, new DateOnly(2026, 12, 1)), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEquivalentTo(new { Total = 0m, Wallet = 0m, AtCounter = 0m, Orders = 0 });
        result.Value.Months.Should().Equal(
            new GetMySpendingMonthResponse("2026-11", 0m, 0m, 0m, 0),
            new GetMySpendingMonthResponse("2026-12", 0m, 0m, 0m, 0));
        result.Value.TopDishes.Should().BeEmpty();
    }

    private static DateOnly Day(string text) => DateOnly.ParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture);
}
