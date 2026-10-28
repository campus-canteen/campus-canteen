namespace CampusCanteen.Domain.Common;

/// <summary>
/// Outcome of an operation that can fail in an expected way. Expected failures (validation, not found,
/// conflicts, business rules) are returned as a failed result and never thrown (README §8.1, D13).
/// </summary>
/// <example>
/// From <c>Order.Cancel</c>:
/// <code>
/// public Result Cancel(DateTime nowUtc, DateTime cutoffUtc)
/// {
///     if (Status != OrderStatus.Placed)
///     {
///         return OrderErrors.InvalidTransition(Status, OrderStatus.Cancelled);   // an Error converts to a failed Result
///     }
///
///     if (nowUtc &gt;= cutoffUtc)
///     {
///         return OrderErrors.CancelWindowClosed;
///     }
///
///     Status = OrderStatus.Cancelled;
///     return Result.Success();
/// }
/// </code>
/// </example>
public class Result
{
    private readonly Error? _error;

    protected Result(Error? error)
    {
        _error = error;
    }

    public bool IsSuccess => _error is null;

    public bool IsFailure => !IsSuccess;

    /// <summary>The failure. Reading it on a successful result is a programming error and throws.</summary>
    public Error Error => _error ?? throw new InvalidOperationException("A successful result has no error.");

    public static Result Success() => new(null);

    public static Result Failure(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new Result(error);
    }

    public static implicit operator Result(Error error) => Failure(error);
}

/// <summary>
/// Outcome that carries a value on success.
/// Return the value or an <see cref="Common.Error"/> directly: both convert implicitly.
/// </summary>
/// <example>
/// From <c>MenuItem.Create</c>:
/// <code>
/// public static Result&lt;MenuItem&gt; Create(string name, string? category, Price price, bool isActive = true)
/// {
///     if (string.IsNullOrWhiteSpace(name))
///     {
///         return MenuItemErrors.NameRequired;   // Error -> failed Result&lt;MenuItem&gt;
///     }
///
///     return new MenuItem(Guid.CreateVersion7(), name.Trim(), category?.Trim() ?? string.Empty, price, isActive);   // value -> successful result
/// }
/// </code>
/// </example>
public sealed class Result<T> : Result
{
    private readonly T? _value;

    private Result(T value)
        : base(null)
    {
        _value = value;
    }

    private Result(Error error)
        : base(error)
    {
    }

    /// <summary>The value. Reading it on a failed result is a programming error and throws.</summary>
    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException($"A failed result has no value (error '{Error.Code}').");

    /// <summary>A successful result. A <c>null</c> value is a programming error: report a missing item as a failure.</summary>
    public static Result<T> Success(T value)
    {
        if (value is null)
        {
            throw new ArgumentNullException(nameof(value), "A successful result needs a value; return an Error instead.");
        }

        return new Result<T>(value);
    }

    public static new Result<T> Failure(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new Result<T>(error);
    }

    public static implicit operator Result<T>(T value) => Success(value);

    public static implicit operator Result<T>(Error error) => Failure(error);
}
