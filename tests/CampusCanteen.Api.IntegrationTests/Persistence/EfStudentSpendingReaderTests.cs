using CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;
using CampusCanteen.Domain.Orders;
using CampusCanteen.Infrastructure.Persistence.Repositories;

namespace CampusCanteen.Api.IntegrationTests.Persistence;

/// <summary>
/// <see cref="EfStudentSpendingReader"/> on its own (R38): the data is arranged through the API, then the reader is called
/// directly and each month's money, the top dishes and the SQL commands it sends are pinned. The student starts with
/// <see cref="Funded"/> RON in the wallet; the dishes cost 10 (soup), 12.50 (stew) and 7.25 (cake).
/// </summary>
[Trait("Rule", "R38")]
public sealed class EfStudentSpendingReaderTests : IAsyncLifetime, IDisposable
{
    private const decimal Funded = 500m;
    private const int TopDishes = 5;

    private static readonly DateOnly Monday = new(2026, 11, 2);
    private static readonly DateOnly Tuesday = Monday.AddDays(1);
    private static readonly DateOnly Wednesday = Monday.AddDays(2);
    private static readonly DateOnly Thursday = Monday.AddDays(3);
    private static readonly TimeOnly Noon = new(12, 0);

    private readonly CanteenApiFactory _factory = new();
    private HttpClient _manager = null!;
    private HttpClient _counter = null!;
    private HttpClient _student = null!;
    private Guid _studentId;

    [Fact]
    public async Task Given_NoOrders_When_Reading_Then_ReturnsNoneAfterOneCommand()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup", 10m);
        await _manager.PublishMenuAsync(Monday, soup.Id);

        var (spending, commands) = await SpendingAsync(Monday, Monday);

        spending.Should().BeSameAs(StudentSpending.None);
        // The orders' sums return no row, so the dishes are never asked for.
        commands.Should().Be(1);
    }

    [Fact]
    public async Task Given_AWalletOrderPlacedForALaterDay_When_Reading_Then_CountsItAlreadyAfterTwoCommands()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup", 10m);
        await _manager.PublishMenuAsync(Tuesday, soup.Id);
        await _student.PlaceOrderAsync(Tuesday, soup.Id, "Wallet");

        var (spending, commands) = await SpendingAsync(Monday, Tuesday);

        spending.Months.Should().Equal(new SpendingMonthRow(2026, 11, Wallet: 10m, AtCounter: 0m, Orders: 1));
        spending.TopDishes.Should().Equal(new SpendingDishRow(soup.Id, "Soup", 1, 10m));
        // The orders' sums, then the dishes' sums.
        commands.Should().Be(2);
        (await _factory.BalanceAsync(_studentId)).Should().Be(Funded - 10m);
    }

    [Fact]
    [Trait("Rule", "R20")]
    public async Task Given_AWalletOrderChangedToMore_When_Reading_Then_CountsItsCurrentTotal()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup", 10m);
        var cake = await _manager.CreateMenuItemAsync("Cake", 7.25m);
        await _manager.PublishMenuAsync(Monday, soup.Id, cake.Id);
        var order = await _student.PlaceOrderAsync(Monday, soup.Id, "Wallet");
        (await _student.UpdateOrderAsync(order.Id, Noon, (soup.Id, 2), (cake.Id, 1))).EnsureSuccessStatusCode();

        var (spending, _) = await SpendingAsync(Monday, Monday);

        spending.Months.Should().Equal(new SpendingMonthRow(2026, 11, Wallet: 27.25m, AtCounter: 0m, Orders: 1));
        spending.TopDishes.Should().Equal(
            new SpendingDishRow(soup.Id, "Soup", 2, 20m),
            new SpendingDishRow(cake.Id, "Cake", 1, 7.25m));
        (await _factory.BalanceAsync(_studentId)).Should().Be(Funded - 27.25m);
    }

    [Fact]
    [Trait("Rule", "R20")]
    public async Task Given_AWalletOrderChangedToLess_When_Reading_Then_CountsOnlyWhatItStillHolds()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup", 10m);
        var stew = await _manager.CreateMenuItemAsync("Stew", 12.50m);
        await _manager.PublishMenuAsync(Monday, soup.Id, stew.Id);
        var order = await _student.PlaceOrderAsync(Monday, "Wallet", (soup.Id, 2), (stew.Id, 1));
        (await _student.UpdateOrderAsync(order.Id, Noon, (stew.Id, 1))).EnsureSuccessStatusCode();

        var (spending, _) = await SpendingAsync(Monday, Monday);

        spending.Months.Should().Equal(new SpendingMonthRow(2026, 11, Wallet: 12.50m, AtCounter: 0m, Orders: 1));
        spending.TopDishes.Should().Equal(new SpendingDishRow(stew.Id, "Stew", 1, 12.50m));
        (await _factory.BalanceAsync(_studentId)).Should().Be(Funded - 12.50m);
    }

    [Fact]
    [Trait("Rule", "R32")]
    public async Task Given_ADishRepricedAfterTheOrder_When_Reading_Then_CountsThePriceItWasOrderedAt()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup", 10m);
        await _manager.PublishMenuAsync(Monday, soup.Id);
        await _student.PlaceOrderAsync(Monday, soup.Id, "Wallet");
        (await _manager.PutAsJsonAsync(
            $"{ApiClientExtensions.MenuItems}/{soup.Id}",
            new UpdateMenuItemRequest("Soup", soup.Category, 99m, true))).EnsureSuccessStatusCode();

        var (spending, _) = await SpendingAsync(Monday, Monday);

        spending.Months.Should().Equal(new SpendingMonthRow(2026, 11, Wallet: 10m, AtCounter: 0m, Orders: 1));
        spending.TopDishes.Should().Equal(new SpendingDishRow(soup.Id, "Soup", 1, 10m));
    }

    [Fact]
    public async Task Given_AWalletOrderCancelled_When_Reading_Then_CountsNothing()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup", 10m);
        await _manager.PublishMenuAsync(Monday, soup.Id);
        var order = await _student.PlaceOrderAsync(Monday, soup.Id, "Wallet");
        (await _student.CancelOrderAsync(order.Id)).EnsureSuccessStatusCode();

        var (spending, commands) = await SpendingAsync(Monday, Monday);

        spending.Should().BeSameAs(StudentSpending.None);
        commands.Should().Be(1);
        (await _factory.BalanceAsync(_studentId)).Should().Be(Funded);
    }

    [Fact]
    public async Task Given_AWalletOrderMarkedNoShow_When_Reading_Then_StillCountsIt()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup", 10m);
        await _manager.PublishMenuAsync(Monday, soup.Id);
        var order = await _student.PlaceOrderAsync(Monday, soup.Id, "Wallet");
        _factory.Clock.Advance(TimeSpan.FromHours(3));
        (await _counter.MarkNoShowAsync(order.Id)).EnsureSuccessStatusCode();

        var (spending, _) = await SpendingAsync(Monday, Monday);

        spending.Months.Should().Equal(new SpendingMonthRow(2026, 11, Wallet: 10m, AtCounter: 0m, Orders: 1));
        spending.TopDishes.Should().Equal(new SpendingDishRow(soup.Id, "Soup", 1, 10m));
        (await _factory.BalanceAsync(_studentId)).Should().Be(Funded - 10m);
    }

    [Fact]
    public async Task Given_AWalletOrderPickedUp_When_Reading_Then_CountsItByWallet()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup", 10m);
        await _manager.PublishMenuAsync(Monday, soup.Id);
        var order = await _student.PlaceOrderAsync(Monday, soup.Id, "Wallet");
        (await _counter.MarkPickedUpAsync(order.Id)).EnsureSuccessStatusCode();

        var (spending, _) = await SpendingAsync(Monday, Monday);

        spending.Months.Should().Equal(new SpendingMonthRow(2026, 11, Wallet: 10m, AtCounter: 0m, Orders: 1));
    }

    [Fact]
    [Trait("Rule", "R27")]
    public async Task Given_AWalletOrderWhosePickupWasUndone_When_Reading_Then_StillCountsIt()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup", 10m);
        await _manager.PublishMenuAsync(Monday, soup.Id);
        var order = await _student.PlaceOrderAsync(Monday, soup.Id, "Wallet");
        (await _counter.MarkPickedUpAsync(order.Id)).EnsureSuccessStatusCode();
        (await _counter.UndoOrderMarkAsync(order.Id)).EnsureSuccessStatusCode();

        var (spending, _) = await SpendingAsync(Monday, Monday);

        spending.Months.Should().Equal(new SpendingMonthRow(2026, 11, Wallet: 10m, AtCounter: 0m, Orders: 1));
        (await _factory.BalanceAsync(_studentId)).Should().Be(Funded - 10m);
    }

    [Fact]
    public async Task Given_AnAtCounterOrderPickedUp_When_Reading_Then_CountsItAtTheCounter()
    {
        var stew = await _manager.CreateMenuItemAsync("Stew", 12.50m);
        await _manager.PublishMenuAsync(Monday, stew.Id);
        var order = await _student.PlaceOrderAsync(Monday, stew.Id);
        (await _counter.MarkPickedUpAsync(order.Id)).EnsureSuccessStatusCode();

        var (spending, commands) = await SpendingAsync(Monday, Monday);

        spending.Months.Should().Equal(new SpendingMonthRow(2026, 11, Wallet: 0m, AtCounter: 12.50m, Orders: 1));
        spending.TopDishes.Should().Equal(new SpendingDishRow(stew.Id, "Stew", 1, 12.50m));
        commands.Should().Be(2);
        (await _factory.BalanceAsync(_studentId)).Should().Be(Funded);
    }

    [Fact]
    public async Task Given_AnAtCounterOrderOnlyPlaced_When_Reading_Then_CountsNothing()
    {
        var stew = await _manager.CreateMenuItemAsync("Stew", 12.50m);
        await _manager.PublishMenuAsync(Monday, stew.Id);
        await _student.PlaceOrderAsync(Monday, stew.Id);

        var (spending, commands) = await SpendingAsync(Monday, Monday);

        spending.Should().BeSameAs(StudentSpending.None);
        commands.Should().Be(1);
    }

    [Fact]
    public async Task Given_AnAtCounterOrderCancelled_When_Reading_Then_CountsNothing()
    {
        var stew = await _manager.CreateMenuItemAsync("Stew", 12.50m);
        await _manager.PublishMenuAsync(Monday, stew.Id);
        var order = await _student.PlaceOrderAsync(Monday, stew.Id);
        (await _student.CancelOrderAsync(order.Id)).EnsureSuccessStatusCode();

        var (spending, _) = await SpendingAsync(Monday, Monday);

        spending.Should().BeSameAs(StudentSpending.None);
    }

    [Fact]
    public async Task Given_AnAtCounterOrderMarkedNoShow_When_Reading_Then_CountsNothing()
    {
        var stew = await _manager.CreateMenuItemAsync("Stew", 12.50m);
        await _manager.PublishMenuAsync(Monday, stew.Id);
        var order = await _student.PlaceOrderAsync(Monday, stew.Id);
        _factory.Clock.Advance(TimeSpan.FromHours(3));
        (await _counter.MarkNoShowAsync(order.Id)).EnsureSuccessStatusCode();

        var (spending, _) = await SpendingAsync(Monday, Monday);

        spending.Should().BeSameAs(StudentSpending.None);
    }

    [Fact]
    [Trait("Rule", "R27")]
    public async Task Given_AnAtCounterOrderWhosePickupWasUndone_When_Reading_Then_CountsNothing()
    {
        var stew = await _manager.CreateMenuItemAsync("Stew", 12.50m);
        await _manager.PublishMenuAsync(Monday, stew.Id);
        var order = await _student.PlaceOrderAsync(Monday, stew.Id);
        (await _counter.MarkPickedUpAsync(order.Id)).EnsureSuccessStatusCode();
        (await _counter.UndoOrderMarkAsync(order.Id)).EnsureSuccessStatusCode();

        var (spending, commands) = await SpendingAsync(Monday, Monday);

        spending.Should().BeSameAs(StudentSpending.None);
        commands.Should().Be(1);
    }

    [Fact]
    [Trait("Rule", "R27")]
    public async Task Given_AnAtCounterOrderPickedUpAgainAfterAnUndo_When_Reading_Then_CountsItAgain()
    {
        var stew = await _manager.CreateMenuItemAsync("Stew", 12.50m);
        await _manager.PublishMenuAsync(Monday, stew.Id);
        var order = await _student.PlaceOrderAsync(Monday, stew.Id);
        (await _counter.MarkPickedUpAsync(order.Id)).EnsureSuccessStatusCode();
        (await _counter.UndoOrderMarkAsync(order.Id)).EnsureSuccessStatusCode();
        (await _counter.MarkPickedUpAsync(order.Id)).EnsureSuccessStatusCode();

        var (spending, _) = await SpendingAsync(Monday, Monday);

        spending.Months.Should().Equal(new SpendingMonthRow(2026, 11, Wallet: 0m, AtCounter: 12.50m, Orders: 1));
        spending.TopDishes.Should().Equal(new SpendingDishRow(stew.Id, "Stew", 1, 12.50m));
    }

    [Fact]
    public async Task Given_OrdersInThreeMonthsAcrossAYearChange_When_Reading_Then_GivesEachMonthOfItsMenuDatesOldestFirst()
    {
        var endOfNovember = new DateOnly(2026, 11, 30);
        var newYearsEve = new DateOnly(2026, 12, 31);
        var fourthOfJanuary = new DateOnly(2027, 1, 4);
        var fifthOfJanuary = new DateOnly(2027, 1, 5);
        var soup = await _manager.CreateMenuItemAsync("Soup", 10m);
        var stew = await _manager.CreateMenuItemAsync("Stew", 12.50m);
        var cake = await _manager.CreateMenuItemAsync("Cake", 7.25m);
        await _manager.PublishMenuAsync(Monday, soup.Id, stew.Id, cake.Id);
        await _manager.PublishMenuAsync(endOfNovember, soup.Id, stew.Id, cake.Id);
        await _manager.PublishMenuAsync(newYearsEve, soup.Id, stew.Id, cake.Id);
        await _manager.PublishMenuAsync(fourthOfJanuary, soup.Id, stew.Id, cake.Id);
        await _manager.PublishMenuAsync(fifthOfJanuary, soup.Id, stew.Id, cake.Id);
        // Placed newest day first, all on 2 Nov: a month is the menu date's, never the day or the order of placing.
        var paidAtCounter = await _student.PlaceOrderAsync(fifthOfJanuary, cake.Id);
        await _student.PlaceOrderAsync(fourthOfJanuary, soup.Id, "Wallet");
        await _student.PlaceOrderAsync(newYearsEve, stew.Id, "Wallet");
        await _student.PlaceOrderAsync(endOfNovember, soup.Id, "Wallet");
        await _student.PlaceOrderAsync(Monday, stew.Id, "Wallet");
        // To Tuesday 5 Jan 2027, 09:30: a pickup is marked on the menu date only (R7). The jump ends every earlier
        // sign-in, so the counter signs in after it.
        _factory.Clock.Advance(TimeSpan.FromDays(64));
        var counter = await _factory.CreateClientAsAsync(AccountRole.CounterStaff);
        (await counter.MarkPickedUpAsync(paidAtCounter.Id)).EnsureSuccessStatusCode();

        var (spending, commands) = await SpendingAsync(new DateOnly(2026, 10, 1), new DateOnly(2027, 1, 31));

        // October has no order, so it has no row.
        spending.Months.Should().Equal(
            new SpendingMonthRow(2026, 11, Wallet: 22.50m, AtCounter: 0m, Orders: 2),
            new SpendingMonthRow(2026, 12, Wallet: 12.50m, AtCounter: 0m, Orders: 1),
            new SpendingMonthRow(2027, 1, Wallet: 10m, AtCounter: 7.25m, Orders: 2));
        spending.TopDishes.Should().Equal(
            new SpendingDishRow(stew.Id, "Stew", 2, 25m),
            new SpendingDishRow(soup.Id, "Soup", 2, 20m),
            new SpendingDishRow(cake.Id, "Cake", 1, 7.25m));
        commands.Should().Be(2);
    }

    [Fact]
    public async Task Given_OrdersOnTheLastDayOfAMonthAndTheFirstOfTheNext_When_Reading_Then_EachCountsInItsOwnMonth()
    {
        var endOfNovember = new DateOnly(2026, 11, 30);
        var startOfDecember = new DateOnly(2026, 12, 1);
        var soup = await _manager.CreateMenuItemAsync("Soup", 10m);
        var stew = await _manager.CreateMenuItemAsync("Stew", 12.50m);
        await _manager.PublishMenuAsync(endOfNovember, soup.Id, stew.Id);
        await _manager.PublishMenuAsync(startOfDecember, soup.Id, stew.Id);
        await _student.PlaceOrderAsync(endOfNovember, soup.Id, "Wallet");
        await _student.PlaceOrderAsync(startOfDecember, stew.Id, "Wallet");

        var (spending, _) = await SpendingAsync(endOfNovember, startOfDecember);

        spending.Months.Should().Equal(
            new SpendingMonthRow(2026, 11, Wallet: 10m, AtCounter: 0m, Orders: 1),
            new SpendingMonthRow(2026, 12, Wallet: 12.50m, AtCounter: 0m, Orders: 1));
    }

    [Fact]
    public async Task Given_OrdersOnFourDays_When_ReadingTheMiddleTwo_Then_CountsBothEndsAndNothingOutside()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup", 10m);
        var stew = await _manager.CreateMenuItemAsync("Stew", 12.50m);
        var cake = await _manager.CreateMenuItemAsync("Cake", 7.25m);
        var tea = await _manager.CreateMenuItemAsync("Tea", 3m);
        await _manager.PublishMenuAsync(Monday, soup.Id);
        await _manager.PublishMenuAsync(Tuesday, stew.Id);
        await _manager.PublishMenuAsync(Wednesday, cake.Id);
        await _manager.PublishMenuAsync(Thursday, tea.Id);
        await _student.PlaceOrderAsync(Monday, soup.Id, "Wallet");
        await _student.PlaceOrderAsync(Tuesday, stew.Id, "Wallet");
        await _student.PlaceOrderAsync(Wednesday, cake.Id, "Wallet");
        await _student.PlaceOrderAsync(Thursday, tea.Id, "Wallet");

        var (spending, _) = await SpendingAsync(Tuesday, Wednesday);

        spending.Months.Should().Equal(new SpendingMonthRow(2026, 11, Wallet: 19.75m, AtCounter: 0m, Orders: 2));
        spending.TopDishes.Should().Equal(
            new SpendingDishRow(stew.Id, "Stew", 1, 12.50m),
            new SpendingDishRow(cake.Id, "Cake", 1, 7.25m));
    }

    [Fact]
    public async Task Given_OrdersOnThreeDays_When_ReadingOneDay_Then_CountsOnlyThatDay()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup", 10m);
        var stew = await _manager.CreateMenuItemAsync("Stew", 12.50m);
        var cake = await _manager.CreateMenuItemAsync("Cake", 7.25m);
        await _manager.PublishMenuAsync(Monday, soup.Id);
        await _manager.PublishMenuAsync(Tuesday, stew.Id);
        await _manager.PublishMenuAsync(Wednesday, cake.Id);
        await _student.PlaceOrderAsync(Monday, soup.Id, "Wallet");
        await _student.PlaceOrderAsync(Tuesday, stew.Id, "Wallet");
        await _student.PlaceOrderAsync(Wednesday, cake.Id, "Wallet");

        var (spending, _) = await SpendingAsync(Tuesday, Tuesday);

        spending.Months.Should().Equal(new SpendingMonthRow(2026, 11, Wallet: 12.50m, AtCounter: 0m, Orders: 1));
        spending.TopDishes.Should().Equal(new SpendingDishRow(stew.Id, "Stew", 1, 12.50m));
    }

    [Fact]
    public async Task Given_OtherStudentsPaidOrdersOnTheSameDay_When_Reading_Then_CountsOnlyTheStudentsOwn()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup", 10m);
        var stew = await _manager.CreateMenuItemAsync("Stew", 12.50m);
        var cake = await _manager.CreateMenuItemAsync("Cake", 7.25m);
        await _manager.PublishMenuAsync(Monday, soup.Id, stew.Id, cake.Id);
        var byWallet = await _factory.CreateStudentAsync();
        await _factory.FundWalletAsync(await byWallet.AccountIdAsync(), 100m);
        await byWallet.PlaceOrderAsync(Monday, "Wallet", (stew.Id, 2));
        var atCounter = await (await _factory.CreateStudentAsync()).PlaceOrderAsync(Monday, cake.Id);
        (await _counter.MarkPickedUpAsync(atCounter.Id)).EnsureSuccessStatusCode();
        await _student.PlaceOrderAsync(Monday, soup.Id, "Wallet");

        var (spending, _) = await SpendingAsync(Monday, Monday);

        spending.Months.Should().Equal(new SpendingMonthRow(2026, 11, Wallet: 10m, AtCounter: 0m, Orders: 1));
        spending.TopDishes.Should().Equal(new SpendingDishRow(soup.Id, "Soup", 1, 10m));
    }

    [Fact]
    public async Task Given_OnlyAnotherStudentsPaidOrder_When_Reading_Then_ReturnsNone()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup", 10m);
        await _manager.PublishMenuAsync(Monday, soup.Id);
        var other = await _factory.CreateStudentAsync();
        await _factory.FundWalletAsync(await other.AccountIdAsync(), 100m);
        await other.PlaceOrderAsync(Monday, soup.Id, "Wallet");

        var (spending, commands) = await SpendingAsync(Monday, Monday);

        spending.Should().BeSameAs(StudentSpending.None);
        commands.Should().Be(1);
    }

    [Fact]
    public async Task Given_ADishOnOrdersOfBothMethodsOnThreeDays_When_Reading_Then_SumsItsPortionsAndMoneyAcrossThem()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup", 10m);
        var stew = await _manager.CreateMenuItemAsync("Stew", 12.50m);
        var cake = await _manager.CreateMenuItemAsync("Cake", 7.25m);
        await _manager.PublishMenuAsync(Monday, soup.Id, stew.Id, cake.Id);
        await _manager.PublishMenuAsync(Tuesday, soup.Id, stew.Id, cake.Id);
        await _manager.PublishMenuAsync(Wednesday, soup.Id, stew.Id, cake.Id);
        await _student.PlaceOrderAsync(Monday, "Wallet", (soup.Id, 2), (stew.Id, 1));
        var tuesday = await _student.PlaceOrderAsync(Tuesday, null, (soup.Id, 1), (cake.Id, 2));
        await _student.PlaceOrderAsync(Wednesday, "Wallet", (soup.Id, 2));
        _factory.Clock.Advance(TimeSpan.FromDays(1));
        (await _counter.MarkPickedUpAsync(tuesday.Id)).EnsureSuccessStatusCode();

        var (spending, commands) = await SpendingAsync(Monday, Wednesday);

        spending.Months.Should().Equal(new SpendingMonthRow(2026, 11, Wallet: 52.50m, AtCounter: 24.50m, Orders: 3));
        spending.TopDishes.Should().Equal(
            new SpendingDishRow(soup.Id, "Soup", 5, 50m),
            new SpendingDishRow(cake.Id, "Cake", 2, 14.50m),
            new SpendingDishRow(stew.Id, "Stew", 1, 12.50m));
        commands.Should().Be(2);
        (await _factory.BalanceAsync(_studentId)).Should().Be(Funded - 52.50m);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(9)]
    public async Task Given_FourDishesPaid_When_ReadingTheTopOnes_Then_GivesTheMostMoneyFirstAndNoMoreThanAsked(int topDishes)
    {
        // Created cheapest first, and the cheapest has the most portions: neither is the order asked for.
        var tea = await _manager.CreateMenuItemAsync("Tea", 3m);
        var cake = await _manager.CreateMenuItemAsync("Cake", 7.25m);
        var soup = await _manager.CreateMenuItemAsync("Soup", 10m);
        var stew = await _manager.CreateMenuItemAsync("Stew", 12.50m);
        await _manager.PublishMenuAsync(Monday, tea.Id, cake.Id, soup.Id, stew.Id);
        await _student.PlaceOrderAsync(Monday, "Wallet", (tea.Id, 2), (cake.Id, 1), (soup.Id, 1), (stew.Id, 1));
        SpendingDishRow[] byMoney =
        [
            new(stew.Id, "Stew", 1, 12.50m),
            new(soup.Id, "Soup", 1, 10m),
            new(cake.Id, "Cake", 1, 7.25m),
            new(tea.Id, "Tea", 2, 6m),
        ];

        var (spending, commands) = await SpendingAsync(Monday, Monday, topDishes);

        spending.TopDishes.Should().Equal(byMoney.Take(topDishes));
        // The cut is of the dishes only: the month still counts every one.
        spending.Months.Should().Equal(new SpendingMonthRow(2026, 11, Wallet: 35.75m, AtCounter: 0m, Orders: 1));
        commands.Should().Be(2);
    }

    [Fact]
    public async Task Given_DishesWithTheSameMoney_When_Reading_Then_MorePortionsFirstThenTheNameIgnoringCaseAndNoNameLast()
    {
        var banana = await _manager.CreateMenuItemAsync("Banana", 10m);
        var apple = await _manager.CreateMenuItemAsync("apple", 10m);
        var gone = await _manager.CreateMenuItemAsync("Aaa gone", 10m);
        var halves = await _manager.CreateMenuItemAsync("Zzz halves", 5m);
        await _manager.PublishMenuAsync(Monday, banana.Id, apple.Id, gone.Id, halves.Id);
        await _student.PlaceOrderAsync(Monday, "Wallet", (banana.Id, 1), (apple.Id, 1), (gone.Id, 1), (halves.Id, 2));
        await _factory.DeleteDishesAsync(gone.Id);

        var (spending, _) = await SpendingAsync(Monday, Monday);

        // 10 RON each. By name alone "Zzz halves" would be last; a case-sensitive order would put "Banana" before
        // "apple"; and a missing name sorts first unless told otherwise.
        spending.TopDishes.Should().Equal(
            new SpendingDishRow(halves.Id, "Zzz halves", 2, 10m),
            new SpendingDishRow(apple.Id, "apple", 1, 10m),
            new SpendingDishRow(banana.Id, "Banana", 1, 10m),
            new SpendingDishRow(gone.Id, null, 1, 10m));
    }

    [Fact]
    public async Task Given_TwoNamelessDishesWithTheSameMoneyAndPortions_When_Reading_Then_OrdersThemByDishId()
    {
        var first = await _manager.CreateMenuItemAsync("Soup", 10m);
        var second = await _manager.CreateMenuItemAsync("Stew", 10m);
        var third = await _manager.CreateMenuItemAsync("Cake", 10m);
        await _manager.PublishMenuAsync(Monday, first.Id, second.Id, third.Id);
        await _student.PlaceOrderAsync(Monday, "Wallet", (third.Id, 1), (first.Id, 1), (second.Id, 1));
        await _factory.DeleteDishesAsync(first.Id, second.Id, third.Id);

        var (spending, _) = await SpendingAsync(Monday, Monday);

        // This pins the outcome, not the reader's last ThenBy: SQLite's GROUP BY already returns the dishes in the order
        // of their ids and the sort keeps equal rows as they came, so the test passes without that clause too (tried).
        // The clause stays, because SQL promises no order for grouped rows.
        spending.TopDishes.Select(dish => dish.MenuItemId).Should().Equal(new[] { first.Id, second.Id, third.Id }.Order());
        spending.TopDishes.Should().OnlyContain(dish => dish.Name == null && dish.Portions == 1 && dish.Amount == 10m);
    }

    [Fact]
    public async Task Given_ADishThatNoLongerExists_When_Reading_Then_KeepsItsIdWithNoNameAfterTwoCommands()
    {
        var soup = await _manager.CreateMenuItemAsync("Soup", 10m);
        var cake = await _manager.CreateMenuItemAsync("Cake", 7.25m);
        await _manager.PublishMenuAsync(Monday, soup.Id, cake.Id);
        await _student.PlaceOrderAsync(Monday, "Wallet", (soup.Id, 2), (cake.Id, 1));
        await _factory.DeleteDishesAsync(soup.Id);

        var (spending, commands) = await SpendingAsync(Monday, Monday);

        spending.Months.Should().Equal(new SpendingMonthRow(2026, 11, Wallet: 27.25m, AtCounter: 0m, Orders: 1));
        spending.TopDishes.Should().Equal(
            new SpendingDishRow(soup.Id, null, 2, 20m),
            new SpendingDishRow(cake.Id, "Cake", 1, 7.25m));
        // The name is a subquery of the dishes' sums, never a third command.
        commands.Should().Be(2);
    }

    public async Task InitializeAsync()
    {
        _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);
        _counter = await _factory.CreateClientAsAsync(AccountRole.CounterStaff);
        _student = await _factory.CreateStudentAsync();
        _studentId = await _student.AccountIdAsync();
        await _factory.FundWalletAsync(_studentId, Funded);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose() => _factory.Dispose();

    /// <summary>The reader on its own <c>DbContext</c>, for the test's student, with the SQL commands it sent.</summary>
    private Task<(StudentSpending Spending, int Commands)> SpendingAsync(DateOnly from, DateOnly to, int topDishes = TopDishes) =>
        _factory.ReadAsync(db => new EfStudentSpendingReader(db).GetAsync(_studentId, from, to, topDishes));
}
