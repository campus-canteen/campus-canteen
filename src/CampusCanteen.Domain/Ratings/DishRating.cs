using CampusCanteen.Domain.Orders;

namespace CampusCanteen.Domain.Ratings;

/// <summary>
/// A student's thumbs up or down for one dish of their own picked-up order (R31, D65). It is its own aggregate, not part
/// of <see cref="Order"/>, so rating never touches the order's <c>Version</c> and cannot conflict with the counter's
/// marks. One per order and dish: a new rating of the same dish replaces the old one, never adds a second.
/// </summary>
public sealed class DishRating
{
    /// <summary>R31: an order can be rated until this many days after its menu date (canteen-local), that day included.</summary>
    public const int RatingDays = 7;

    // EF Core binds this constructor too and sets the other columns through their private setters (step F5: at most five
    // parameters; ModelMatchesMigrationsTests checks the model did not change).
    private DishRating(Guid id, Guid orderId, Guid studentId, Guid menuItemId)
    {
        Id = id;
        OrderId = orderId;
        StudentId = studentId;
        MenuItemId = menuItemId;
    }

    public Guid Id { get; }

    public Guid OrderId { get; }

    public Guid StudentId { get; }

    public Guid MenuItemId { get; }

    /// <summary><c>true</c> for thumbs up, <c>false</c> for thumbs down.</summary>
    public bool Liked { get; private set; }

    /// <summary>When the student last rated this dish of this order.</summary>
    public DateTime RatedAtUtc { get; private set; }

    /// <summary>R31: whether an order with this status and menu date can be rated on <paramref name="todayLocal"/>.</summary>
    public static bool IsOpen(OrderStatus status, DateOnly menuDate, DateOnly todayLocal) =>
        status == OrderStatus.PickedUp && todayLocal <= menuDate.AddDays(RatingDays);

    /// <summary>
    /// The checks of <see cref="Rate"/> that need only the request: at least one rating, each with a dish and a
    /// <c>liked</c>, each dish once. A handler runs it before reading anything stored, so a malformed request is a 400.
    /// </summary>
    public static Result CanRate(IReadOnlyCollection<NewDishRating> ratings)
    {
        ArgumentNullException.ThrowIfNull(ratings);

        if (ratings.Count == 0)
        {
            return DishRatingErrors.EmptyRatings;
        }

        if (ratings.Any(rating => rating is null || rating.MenuItemId == Guid.Empty))
        {
            return DishRatingErrors.MenuItemRequired;
        }

        if (ratings.Any(rating => rating.Liked is null))
        {
            return DishRatingErrors.LikedRequired;
        }

        return ratings.Select(rating => rating.MenuItemId).Distinct().Count() != ratings.Count
            ? DishRatingErrors.DuplicateDish
            : Result.Success();
    }

    /// <summary>
    /// R31: rates dishes of <paramref name="order"/>. The order must be picked up, it must be no later than
    /// <see cref="RatingDays"/> days after its menu date, and every dish must be on it. A dish already rated has its
    /// rating in <paramref name="existing"/> changed in place; the ratings returned are the new ones, for the caller to
    /// add. All-or-nothing: on any error nothing changes. Whose order it is is the caller's check (another student's order
    /// is not found, R16).
    /// </summary>
    public static Result<IReadOnlyList<DishRating>> Rate(
        Order order,
        IReadOnlyList<DishRating> existing,
        IReadOnlyCollection<NewDishRating> ratings,
        DateOnly todayLocal,
        DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(existing);
        EnsureUtc(nowUtc);
        if (existing.Any(rating => rating.OrderId != order.Id))
        {
            throw new ArgumentException("Every existing rating must belong to the order.", nameof(existing));
        }

        var valid = CanRate(ratings);
        if (valid.IsFailure)
        {
            return valid.Error;
        }

        var allowed = CheckOrder(order, ratings, todayLocal);
        return allowed.IsFailure ? allowed.Error : Apply(order, existing, ratings, nowUtc);
    }

    private static Result CheckOrder(Order order, IReadOnlyCollection<NewDishRating> ratings, DateOnly todayLocal)
    {
        if (order.Status != OrderStatus.PickedUp)
        {
            return DishRatingErrors.OrderNotPickedUp;
        }

        if (!IsOpen(order.Status, order.MenuDate, todayLocal))
        {
            return DishRatingErrors.RatingClosed;
        }

        var missing = ratings.FirstOrDefault(rating => !order.Lines.Any(line => line.MenuItemId == rating.MenuItemId));
        return missing is null ? Result.Success() : DishRatingErrors.DishNotOnOrder(missing.MenuItemId);
    }

    private static List<DishRating> Apply(
        Order order,
        IReadOnlyList<DishRating> existing,
        IReadOnlyCollection<NewDishRating> ratings,
        DateTime nowUtc)
    {
        var added = new List<DishRating>();
        foreach (var rating in ratings)
        {
            // CanRate refused a missing Liked, so Value is always there.
            var liked = rating.Liked!.Value;
            var kept = existing.FirstOrDefault(old => old.MenuItemId == rating.MenuItemId);
            if (kept is null)
            {
                added.Add(new DishRating(Guid.CreateVersion7(), order.Id, order.StudentId, rating.MenuItemId) { Liked = liked, RatedAtUtc = nowUtc });
            }
            else
            {
                kept.Liked = liked;
                kept.RatedAtUtc = nowUtc;
            }
        }

        return added;
    }

    /// <summary>A local instant would be stored as if it were UTC: a bug in the caller, hence an exception (as <c>Order</c>).</summary>
    private static void EnsureUtc(DateTime value)
    {
        if (value.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException($"Must be a UTC instant (Kind is {value.Kind}).", nameof(value));
        }
    }
}
