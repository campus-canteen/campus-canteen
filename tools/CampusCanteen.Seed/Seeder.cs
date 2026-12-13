using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.MenuItems;
using CampusCanteen.Domain.Orders;
using CampusCanteen.Domain.Ratings;

using Microsoft.Extensions.DependencyInjection;

namespace CampusCanteen.Seed;

/// <summary>
/// Writes a SYNTHETIC order history day by day <b>through the domain</b>: <see cref="DailyMenu.Publish"/> with that day as
/// "today", <see cref="Order.Place"/>, portions and a pickup window reserved, then picked up, no-show or cancelled with
/// that day's instants. Every rule the API enforces (stock never negative, slot capacity, one order per student and day)
/// therefore holds in the seeded data too. One <c>DbContext</c> scope and one save per day.
/// </summary>
/// <remarks>
/// SYNTHETIC ratings (R31, D65) are drawn by <paramref name="ratings"/>, from a second <see cref="Random"/>, so a seed's
/// menus and orders are the same with or without them.
/// </remarks>
internal sealed class Seeder(
    IServiceProvider services,
    SeedCalendar calendar,
    Random random,
    IReadOnlyList<int>? examWeeks,
    SyntheticRatings ratings)
{
    private const double CancelledShare = 0.03;
    private const double NoShowShare = 0.05;
    private const double SecondDishShare = 0.2;
    private const double StockMargin = 1.3;
    private const double SlotMargin = 1.2;

    /// <summary>The SYNTHETIC dishes, with SYNTHETIC descriptions and allergens (D49): made up, never a real recipe.</summary>
    private static readonly SeedDish[] Dishes =
    [
        new("Tomato soup (SYNTHETIC)", "Soup", 8.5m, 0.30, "SYNTHETIC: tomatoes, onion and celery, with croutons.", Allergens.Gluten | Allergens.Celery, 0.62),
        new("Chicken schnitzel (SYNTHETIC)", "Main", 22m, 0.30, "SYNTHETIC: breaded chicken breast with mashed potatoes.", Allergens.Gluten | Allergens.Eggs | Allergens.Milk, 0.84),
        new("Vegetable risotto (SYNTHETIC)", "Main", 19m, 0.25, "SYNTHETIC: rice with seasonal vegetables and parmesan.", Allergens.Milk | Allergens.Celery, 0.71),
        new("Apple pie (SYNTHETIC)", "Dessert", 7m, 0.15, "SYNTHETIC: apples and cinnamon in a butter crust.", Allergens.Gluten | Allergens.Eggs | Allergens.Milk, 0.88),
    ];

    private readonly SyntheticDemand _demand = new(random, examWeeks);

    /// <summary>The dishes' liked shares by name, for a test that checks the seeded ratings against them.</summary>
    internal static IReadOnlyDictionary<string, double> LikedShares { get; } = Dishes.ToDictionary(dish => dish.Name, dish => dish.LikedShare);

    public async Task<SeedSummary> RunAsync(IReadOnlyList<DateOnly> days, CancellationToken cancellationToken)
    {
        var dishIds = await EnsureDishesAsync(cancellationToken);
        var summary = new SeedSummary(days[0], days[^1]);
        for (var index = 0; index < days.Count; index++)
        {
            var week = (days[index].DayNumber - days[0].DayNumber) / 7;
            var portions = _demand.PortionsFor(days[index], index, week);
            summary.Add(await SeedDayAsync(days[index], portions, dishIds, cancellationToken));
        }

        return summary;
    }

    /// <summary>The menus of the range: refuses to mix SYNTHETIC history into days that already have one.</summary>
    public async Task<int> CountMenusAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        using var scope = services.CreateScope();
        var menus = await scope.ServiceProvider.GetRequiredService<IDailyMenuRepository>().GetAllAsync(from, to, cancellationToken);
        return menus.Count;
    }

    private async Task<Guid[]> EnsureDishesAsync(CancellationToken cancellationToken)
    {
        using var scope = services.CreateScope();
        var menuItems = scope.ServiceProvider.GetRequiredService<IMenuItemRepository>();
        var existing = await menuItems.GetAllAsync(cancellationToken);
        var ids = new List<Guid>();
        foreach (var seed in Dishes)
        {
            var dish = existing.FirstOrDefault(item => item.Name == seed.Name)
                ?? MenuItem.Create(seed.Name, seed.Category, Price.Create(seed.Price).Value, description: seed.Description, allergens: seed.Allergens).Value;
            if (!existing.Contains(dish))
            {
                Ensure(await menuItems.AddAsync(dish, cancellationToken), $"add {seed.Name}");
            }

            ids.Add(dish.Id);
        }

        Ensure(await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(cancellationToken), "save the dishes");
        return [.. ids];
    }

    private async Task<DaySummary> SeedDayAsync(DateOnly day, int portions, Guid[] dishIds, CancellationToken cancellationToken)
    {
        var plan = PlanOrders(portions, dishIds);
        var menu = DailyMenu.Publish(day, Entries(plan, dishIds), Slots(plan), today: day).Value;
        var orders = plan.Select(planned => PlaceOrder(menu, day, planned)).ToList();
        var cancelled = orders.Count(order => order.Status == OrderStatus.Cancelled);
        var dayRatings = RateOrders(orders, day, dishIds);

        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;
        Ensure(await provider.GetRequiredService<IDailyMenuRepository>().AddAsync(menu, cancellationToken), $"publish {day}");
        var orderRepository = provider.GetRequiredService<IOrderRepository>();
        foreach (var order in orders)
        {
            Ensure(await orderRepository.AddAsync(order, cancellationToken), $"add an order on {day}");
        }

        await provider.GetRequiredService<IDishRatingRepository>().AddAsync(dayRatings, cancellationToken);
        Ensure(await provider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(cancellationToken), $"save {day}");
        var counted = orders.Where(order => order.Status != OrderStatus.Cancelled).Sum(order => order.Lines.Sum(line => line.Quantity));
        return new DaySummary(orders.Count, cancelled, counted, dayRatings.Count, dayRatings.Count(rating => rating.Liked));
    }

    /// <summary>
    /// SYNTHETIC ratings of the day's picked-up orders, through <see cref="DishRating.Rate"/> (R31): a rated order gets a
    /// thumbs up or down for every dish on it, an hour after its pickup window ends, on its own menu day.
    /// </summary>
    private List<DishRating> RateOrders(List<Order> orders, DateOnly day, Guid[] dishIds)
    {
        var dayRatings = new List<DishRating>();
        foreach (var order in orders.Where(order => order.Status == OrderStatus.PickedUp))
        {
            if (!ratings.Rates())
            {
                continue;
            }

            NewDishRating[] rated = [.. order.Lines.Select(line =>
                new NewDishRating(line.MenuItemId, ratings.Likes(Dishes[Array.IndexOf(dishIds, line.MenuItemId)].LikedShare)))];
            var nowUtc = calendar.ToUtc(day, order.Pickup.End.AddHours(1));
            var result = DishRating.Rate(order, [], rated, todayLocal: day, nowUtc);
            Ensure(result, $"rate an order on {day}");
            dayRatings.AddRange(result.Value);
        }

        return dayRatings;
    }

    /// <summary>
    /// The day's orders, each with its lines and its pickup window, until the planned portions reach the demand. The
    /// window is chosen here, before the menu exists, so <see cref="Slots"/> can size every window from its bookings.
    /// </summary>
    private List<PlannedOrder> PlanOrders(int portions, Guid[] dishIds)
    {
        var plan = new List<PlannedOrder>();
        var planned = 0;
        while (planned < portions)
        {
            var first = PickDish(dishIds);
            var second = PickDish(dishIds);
            NewOrderLine[] lines = random.NextDouble() < SecondDishShare && second != first
                ? [Line(first, dishIds), Line(second, dishIds)]
                : [Line(first, dishIds)];
            plan.Add(new PlannedOrder(lines, SeedCalendar.PickupStarts[PickSlot()]));
            planned += lines.Length;
        }

        return plan;
    }

    /// <summary>One portion at the dish's seed price (D66: every order line keeps its price).</summary>
    private static NewOrderLine Line(Guid dishId, Guid[] dishIds) =>
        new(dishId, 1) { UnitPrice = Dishes[Array.IndexOf(dishIds, dishId)].Price };

    private Guid PickDish(Guid[] dishIds)
    {
        var roll = random.NextDouble();
        for (var i = 0; i < Dishes.Length; i++)
        {
            roll -= Dishes[i].Share;
            if (roll < 0)
            {
                return dishIds[i];
            }
        }

        return dishIds[^1];
    }

    /// <summary>Stock per dish: what the plan orders, plus a margin, so the menu never runs out (R4 still checks it).</summary>
    private static IEnumerable<NewMenuEntry> Entries(List<PlannedOrder> plan, Guid[] dishIds) =>
        dishIds.Select(id => new NewMenuEntry(
            id,
            (int)Math.Ceiling(plan.Sum(order => order.Lines.Count(line => line.MenuItemId == id)) * StockMargin) + 5));

    /// <summary>
    /// The 12 windows of 15 minutes from 12:00 to 15:00 (D3), each sized from the orders planned into it plus a margin,
    /// like the stock: a booking can never find its window full (R3 still checks it). One capacity for every window was
    /// not enough: the lunch-peak windows took more than their share and, now and then, overflowed.
    /// </summary>
    private static IEnumerable<NewPickupSlot> Slots(List<PlannedOrder> plan) =>
        SeedCalendar.PickupStarts.Select(start => new NewPickupSlot(
            start,
            start.AddMinutes(15),
            (int)Math.Ceiling(plan.Count(order => order.Pickup == start) * SlotMargin) + 5));

    private Order PlaceOrder(DailyMenu menu, DateOnly day, PlannedOrder planned)
    {
        var slot = menu.Slots.First(candidate => candidate.Window.Start == planned.Pickup);
        var lines = planned.Lines;
        var order = Order.Place(NewStudentId(), day, slot.Window, calendar.PlacedAtUtc(day, random), lines).Value;
        foreach (var line in lines)
        {
            Ensure(menu.ReservePortions(line.MenuItemId, line.Quantity), $"reserve on {day}");
        }

        Ensure(menu.BookSlot(slot.Window.Start), $"book a slot on {day}");
        Ensure(Finish(menu, order, day), $"finish an order on {day}");
        return order;
    }

    /// <summary>Lunch peaks between 12:30 and 13:30: windows 2 to 5 are twice as likely.</summary>
    private int PickSlot()
    {
        var pick = random.Next(16);
        return pick < 12 ? pick : 2 + (pick - 12);
    }

    /// <summary>The day's end for one order: cancelled before the cutoff (R2, R8), a no-show after its window (R6), or picked up (R7).</summary>
    private Result Finish(DailyMenu menu, Order order, DateOnly day)
    {
        var roll = random.NextDouble();
        if (roll < CancelledShare)
        {
            return Cancel(menu, order, day);
        }

        return roll < CancelledShare + NoShowShare
            ? order.MarkNoShow(calendar.ToUtc(day, order.Pickup.End.AddHours(1)), calendar.ToUtc(day, order.Pickup.End))
            : order.MarkPickedUp(day);
    }

    private Result Cancel(DailyMenu menu, Order order, DateOnly day)
    {
        // Halfway between placing and the cutoff: always before the cutoff, as R2 requires.
        var cutoffUtc = calendar.CutoffUtc(day);
        var cancelled = order.Cancel(order.PlacedAtUtc + ((cutoffUtc - order.PlacedAtUtc) / 2), cutoffUtc);
        if (cancelled.IsFailure)
        {
            return cancelled;
        }

        foreach (var line in order.Lines)
        {
            Ensure(menu.ReleasePortions(line.MenuItemId, line.Quantity), $"release on {day}");
        }

        return menu.ReleaseSlot(order.Pickup.Start);
    }

    private Guid NewStudentId()
    {
        Span<byte> bytes = stackalloc byte[16];
        random.NextBytes(bytes);
        return new Guid(bytes);
    }

    /// <summary>A seeded step the domain refuses is a bug in this tool, never an expected outcome: stop loudly.</summary>
    private static void Ensure(Result result, string step)
    {
        if (result.IsFailure)
        {
            throw new InvalidOperationException($"Seeding failed to {step}: {result.Error.Code} ({result.Error.Message})");
        }
    }

    /// <summary>One order of the day's plan: its lines and the start of the pickup window it books.</summary>
    private sealed record PlannedOrder(NewOrderLine[] Lines, TimeOnly Pickup);
}
