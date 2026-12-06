using CampusCanteen.Api.Features.Forecast.GetDemandForecast;
using CampusCanteen.Api.Features.Orders.PlaceOrder;
using CampusCanteen.Domain.DailyMenus;

namespace CampusCanteen.Api.IntegrationTests.Features.Forecast.GetDemandForecast;

/// <summary>
/// The forecast end to end. Arranged through the API on Mon 2 Nov 09:30: a menu every day of that week and 3, 2, 4, 1, 5
/// orders of one portion; then the clock moves to Sat 7 Nov, so that week is the finished history and the baseline
/// repeats it for Mon 9 to Fri 13 Nov.
/// </summary>
public sealed class GetDemandForecastEndpointTests : IAsyncLifetime, IDisposable
{
    private const string Route = "/api/v1/menu/forecast";
    private static readonly DateOnly Monday = new(2026, 11, 2);
    private static readonly int[] OrdersPerDay = [3, 2, 4, 1, 5];

    /// <summary>
    /// The 22 working days from Mon 2 Nov to Thu 3 Dec 2026: weekends out, and Mon 30 Nov and Tue 1 Dec, which are
    /// holidays in the API's <c>Canteen:Holidays</c>. One more than SSA's minimum of 21 (D35).
    /// </summary>
    private static readonly DateOnly[] TwentyTwoWorkingDays =
    [
        .. Enumerable.Range(0, 32).Select(Monday.AddDays)
            .Where(date => date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
            .Where(date => date != new DateOnly(2026, 11, 30) && date != new DateOnly(2026, 12, 1)),
    ];

    // R29 set aside (D61): these tests turn students away from a sold-out dish with orders larger than its share.
    private readonly CanteenApiFactory _factory = new(CanteenApiFactory.WholeDishShare);
    private HttpClient _manager = null!;

    [Fact]
    [Trait("Rule", "R10")]
    public async Task Given_AFinishedWeekOfOrders_When_Forecasting_Then_Returns200WithLastWeekRepeatedAndChangesNoStock()
    {
        await ArrangeAWeekOfOrdersAsync();
        var stockBefore = await PortionsLeftAsync();

        var response = await _manager.GetAsync($"{Route}?days=5");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetDemandForecastResponse>();
        body.Should().BeEquivalentTo(new
        {
            Mode = "baseline",
            Model = "seasonal-naive",
            HistoryFrom = Monday,
            HistoryTo = Monday.AddDays(4),
            HistoryDays = 5,
            Note = GetDemandForecastResponse.SuggestionNote,
        });
        body!.Days.Select(day => (day.Date, day.Portions)).Should().Equal(
            (new DateOnly(2026, 11, 9), 3), (new DateOnly(2026, 11, 10), 2), (new DateOnly(2026, 11, 11), 4),
            (new DateOnly(2026, 11, 12), 1), (new DateOnly(2026, 11, 13), 5));
        (await PortionsLeftAsync()).Should().Be(stockBefore);
        (await _factory.InDatabaseAsync(db => db.ForecastLogs.AsNoTracking().SingleAsync())).Should().BeEquivalentTo(new
        {
            Days = 5,
            HistoryDays = 5,
            Provider = "Baseline",
            Model = "seasonal-naive",
            Outcome = "ok",
            Result = "3,2,4,1,5",
        });
    }

    [Fact]
    public async Task Given_AFinishedWeekOfOrders_When_UsingTheBriefsRoute_Then_ItAnswersTheSameDays()
    {
        await ArrangeAWeekOfOrdersAsync();
        var v1 = await _manager.GetFromJsonAsync<GetDemandForecastResponse>($"{Route}?days=3");

        var response = await _manager.GetAsync("/api/menu/forecast?days=3");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<GetDemandForecastResponse>())!.Days.Should().BeEquivalentTo(v1!.Days, options => options.WithStrictOrdering());
        (await _factory.InDatabaseAsync(db => db.ForecastLogs.CountAsync())).Should().Be(2);
    }

    [Fact]
    [Trait("Rule", "R10")]
    public async Task Given_AWeekOfTwoDishesAndAPublishedMenu_When_Forecasting_Then_TheMenuIsSplitByTheDishesWeightsAndNoStockChanges()
    {
        var (soup, stew, salad) = await ArrangeAWeekOfSoupAndStewAsync();
        // Saturday 7 Nov, 09:00: the week is finished history. Monday 9 Nov gets a menu with the salad, never served.
        _factory.Clock.Advance(TimeSpan.FromDays(5) - TimeSpan.FromMinutes(30));
        await _manager.PublishMenuAsync(new DateOnly(2026, 11, 9), soup, stew, salad);
        var stockBefore = await PortionsLeftAsync();

        var response = await _manager.GetAsync($"{Route}?days=5");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetDemandForecastResponse>();
        // Monday 2 Nov had 4 portions: soup 3 of 4 on a menu of 2 weighs 1.5, stew 0.5, the salad 1.0 (sum 3).
        body!.Days[0].Should().BeEquivalentTo(new { Portions = 4 });
        body.Days[0].Dishes.Should().BeEquivalentTo(
            new[]
            {
                new GetDemandForecastDishResponse(stew, "Beef stew", 1, 1, 1),
                new GetDemandForecastDishResponse(salad, "Green salad", 1, 1, 1),
                new GetDemandForecastDishResponse(soup, "Tomato soup", 2, 2, 2),
            },
            options => options.WithStrictOrdering());
        body.Days.Skip(1).Should().OnlyContain(day => day.Dishes.Count == 0);
        body.DishWeights.Should().BeEquivalentTo(
            new[]
            {
                new GetDemandForecastDishWeightResponse(stew, "Beef stew", 0.5, 5),
                new GetDemandForecastDishWeightResponse(salad, "Green salad", 1.0, 0),
                new GetDemandForecastDishWeightResponse(soup, "Tomato soup", 1.5, 5),
            },
            options => options.WithStrictOrdering());
        (await PortionsLeftAsync()).Should().Be(stockBefore);
    }

    [Fact]
    [Trait("Rule", "R19")]
    public async Task Given_ASoldOutDishThatTurnedPortionsAway_When_Forecasting_Then_ItsWeightCountsThemAsDemand()
    {
        var (soup, stew, _) = await ArrangeAWeekOfSoupAndStewAsync();
        // Still Mon 2 Nov 09:30: a fifth student asks for 10 stews of the 9 left and is turned away (R19).
        var refused = await (await _factory.CreateStudentAsync()).PostAsJsonAsync(
            ApiClientExtensions.Orders,
            new PlaceOrderRequest(Monday, new TimeOnly(12, 0), [new PlaceOrderLineRequest(stew, 10)]));
        refused.StatusCode.Should().Be(HttpStatusCode.Conflict);
        _factory.Clock.Advance(TimeSpan.FromDays(5) - TimeSpan.FromMinutes(30));

        var body = await (await _manager.GetAsync($"{Route}?days=5")).Content.ReadFromJsonAsync<GetDemandForecastResponse>();

        // Monday: soup 3 and stew 1 + 10 of 14 on a menu of 2 → 0.43 and 1.57; the other days 1.5 and 0.5. Means 1.29, 0.71.
        body!.DishWeights.Where(weight => weight.DaysServed > 0).Should().BeEquivalentTo(
            new[]
            {
                new GetDemandForecastDishWeightResponse(stew, "Beef stew", 0.71, 5),
                new GetDemandForecastDishWeightResponse(soup, "Tomato soup", 1.29, 5),
            },
            options => options.WithStrictOrdering());
    }

    [Fact]
    public async Task Given_NoOrdersYet_When_Forecasting_Then_Returns422NotEnoughHistory()
    {
        var response = await _manager.GetAsync(Route);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await response.ReadProblemCodeAsync()).Should().Be("Forecast.NotEnoughHistory");
        (await _factory.InDatabaseAsync(db => db.ForecastLogs.AsNoTracking().SingleAsync())).Outcome.Should().Be("Forecast.NotEnoughHistory");
    }

    [Fact]
    [Trait("Rule", "R10")]
    public async Task Given_MlNetAndTwentyTwoWorkingDaysOfOrders_When_Forecasting_Then_SsaAnswersWithIntervalsAndChangesNoStock()
    {
        using var factory = new CanteenApiFactory(("Ai:Provider", "MlNet"));
        var client = await factory.CreateClientAsAsync(AccountRole.Manager);
        await ArrangeOrdersAsync(factory, client, TwentyTwoWorkingDays);
        // Saturday 5 Dec, 09:00: every arranged day is finished history.
        factory.Clock.Advance(TimeSpan.FromDays(33) - TimeSpan.FromMinutes(30));

        // 33 days on, the first sign-in has expired (14 days, ADR-042, on the same clock): the manager signs in again.
        client = await factory.CreateClientAsAsync(AccountRole.Manager);
        var stockBefore = await PortionsLeftAsync(factory);

        var response = await client.GetAsync($"{Route}?days=5");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<GetDemandForecastResponse>();
        body.Should().BeEquivalentTo(new
        {
            Mode = "ml",
            Model = "ssa-w10-s60-rauto",
            HistoryFrom = Monday,
            HistoryTo = new DateOnly(2026, 12, 3),
            HistoryDays = 22,
        });
        body!.Days.Select(day => day.Date).Should().Equal(
            new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 8), new DateOnly(2026, 12, 9), new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 11));
        body.Days.Should().OnlyContain(day => day.Lower <= day.Portions && day.Portions <= day.Upper);
        (await PortionsLeftAsync(factory)).Should().Be(stockBefore);
        (await factory.InDatabaseAsync(db => db.ForecastLogs.AsNoTracking().SingleAsync())).Should().BeEquivalentTo(new
        {
            Provider = "MlNet",
            Model = "ssa-w10-s60-rauto",
            Mode = "ml",
            FallbackReason = (string?)null,
            Outcome = "ok",
            HistoryDays = 22,
        });
    }

    [Fact]
    public async Task Given_MlNetAndOneWeekOfOrders_When_Forecasting_Then_TheBaselineAnswersAndTheLogSaysWhy()
    {
        using var factory = new CanteenApiFactory(("Ai:Provider", "MlNet"));
        var client = await factory.CreateClientAsAsync(AccountRole.Manager);
        await ArrangeOrdersAsync(factory, client, [.. Enumerable.Range(0, 5).Select(Monday.AddDays)]);
        factory.Clock.Advance(TimeSpan.FromDays(5) - TimeSpan.FromMinutes(30));

        var response = await client.GetAsync($"{Route}?days=5");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<GetDemandForecastResponse>())!.Mode.Should().Be("baseline");
        (await factory.InDatabaseAsync(db => db.ForecastLogs.AsNoTracking().SingleAsync())).Should().BeEquivalentTo(new
        {
            Provider = "MlNet",
            Model = "seasonal-naive",
            Mode = "baseline",
            FallbackReason = "Forecast.NotEnoughHistory",
            Outcome = "ok",
        });
    }

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    public async Task Given_DaysOutsideOneToTen_When_Forecasting_Then_Returns400InvalidDays(int days)
    {
        var response = await _manager.GetAsync($"{Route}?days={days}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadProblemCodeAsync()).Should().Be("Forecast.InvalidDays");
        (await _factory.InDatabaseAsync(db => db.ForecastLogs.AsNoTracking().SingleAsync())).Days.Should().Be(days);
    }

    public async Task InitializeAsync() => _manager = await _factory.CreateClientAsAsync(AccountRole.Manager);

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose()
    {
        _factory.Dispose();
    }

    private async Task ArrangeAWeekOfOrdersAsync()
    {
        await ArrangeOrdersAsync(_factory, _manager, [.. Enumerable.Range(0, 5).Select(Monday.AddDays)]);

        // Saturday 7 Nov, 09:00: Monday to Friday are finished working days.
        _factory.Clock.Advance(TimeSpan.FromDays(5) - TimeSpan.FromMinutes(30));
    }

    /// <summary>
    /// A menu on each day and, on the i-th day, <see cref="OrdersPerDay"/>[i % 5] orders of one portion: a weekly shape.
    /// All placed on Mon 2 Nov 09:30, before every cutoff (future dates may be ordered, D11). The manager publishes; the
    /// k-th order of a day is the k-th student's, so no student orders twice on one date (R11).
    /// </summary>
    private static async Task ArrangeOrdersAsync(CanteenApiFactory factory, HttpClient manager, DateOnly[] days)
    {
        var students = new List<HttpClient>();
        for (var student = 0; student < OrdersPerDay.Max(); student++)
        {
            students.Add(await factory.CreateStudentAsync());
        }

        var soup = await manager.CreateMenuItemAsync("Tomato soup");
        for (var day = 0; day < days.Length; day++)
        {
            await manager.PublishMenuAsync(days[day], soup.Id);
            for (var order = 0; order < OrdersPerDay[day % OrdersPerDay.Length]; order++)
            {
                await students[order].PlaceOrderAsync(days[day], soup.Id);
            }
        }
    }

    /// <summary>
    /// Mon 2 to Fri 6 Nov, each day a menu of soup and stew; the first student orders the stew and three others the soup,
    /// so every day has 4 portions and the stew on its menu is counted with what it sold (D45).
    /// </summary>
    private async Task<(Guid Soup, Guid Stew, Guid Salad)> ArrangeAWeekOfSoupAndStewAsync()
    {
        var students = new List<HttpClient>();
        for (var student = 0; student < 4; student++)
        {
            students.Add(await _factory.CreateStudentAsync());
        }

        var soup = (await _manager.CreateMenuItemAsync("Tomato soup")).Id;
        var stew = (await _manager.CreateMenuItemAsync("Beef stew")).Id;
        var salad = (await _manager.CreateMenuItemAsync("Green salad")).Id;
        foreach (var date in Enumerable.Range(0, 5).Select(Monday.AddDays))
        {
            await _manager.PublishMenuAsync(date, soup, stew);
            await students[0].PlaceOrderAsync(date, stew);
            foreach (var student in students.Skip(1))
            {
                await student.PlaceOrderAsync(date, soup);
            }
        }

        return (soup, stew, salad);
    }

    private Task<int> PortionsLeftAsync() => PortionsLeftAsync(_factory);

    private static Task<int> PortionsLeftAsync(CanteenApiFactory factory) =>
        factory.InDatabaseAsync(db => db.Set<DailyMenuEntry>().AsNoTracking().SumAsync(entry => entry.PortionsLeft));
}
