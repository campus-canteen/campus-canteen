namespace CampusCanteen.Domain.Common;

/// <summary>
/// An expected failure. <see cref="Code"/> is stable (for example <c>"MenuItem.NotFound"</c>):
/// clients and Postman tests assert on it, so never rename an existing code.
/// </summary>
/// <remarks>
/// Each aggregate keeps its codes in one static class next to it, for example
/// <c>Domain/MenuItems/MenuItemErrors.cs</c>:
/// <code>
/// public static class MenuItemErrors
/// {
///     public static Error NotFound(Guid id) =>
///         Error.NotFound("MenuItem.NotFound", $"Menu item '{id}' was not found.");
/// }
/// </code>
/// </remarks>
public sealed record Error(string Code, string Message, ErrorType Type)
{
    /// <summary>
    /// For a refusal that ends by itself (R30's sign-in lock): how long until the same request may succeed. The API
    /// sends it as a <c>Retry-After</c> header; <c>null</c> for every other error.
    /// </summary>
    public TimeSpan? RetryAfter { get; init; }

    public static Error Validation(string code, string message) => new(code, message, ErrorType.Validation);

    public static Error NotFound(string code, string message) => new(code, message, ErrorType.NotFound);

    public static Error Conflict(string code, string message) => new(code, message, ErrorType.Conflict);

    public static Error BusinessRule(string code, string message) => new(code, message, ErrorType.BusinessRule);

    public static Error Unauthorized(string code, string message) => new(code, message, ErrorType.Unauthorized);

    public static Error TooManyRequests(string code, string message) => new(code, message, ErrorType.TooManyRequests);

    public static Error Unavailable(string code, string message) => new(code, message, ErrorType.Unavailable);
}
