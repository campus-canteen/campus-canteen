using CampusCanteen.Domain.Common;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Common;

/// <summary>
/// The one place where an <see cref="Error"/> becomes an HTTP response (README §7, "Error → HTTP mapping").
/// Every error is an RFC 9457 <c>ProblemDetails</c> with the error code in the <c>code</c> extension,
/// so Postman and integration tests can assert on the code and not only on the status.
/// </summary>
/// <example>
/// <code>
/// private static async Task&lt;Results&lt;Ok&lt;MenuItemResponse&gt;, ProblemHttpResult&gt;&gt; HandleAsync(
///     Guid id, IMenuItemRepository repository, CancellationToken cancellationToken)
/// {
///     var result = await repository.GetByIdAsync(id, cancellationToken);
///
///     return result.IsSuccess
///         ? TypedResults.Ok(MenuItemResponse.From(result.Value))
///         : result.Error.ToProblem();
/// }
/// </code>
/// </example>
public static class ErrorHttpMapping
{
    public static int ToStatusCode(this ErrorType type) => type switch
    {
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        ErrorType.BusinessRule => StatusCodes.Status422UnprocessableEntity,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unmapped error type."),
    };

    public static ProblemHttpResult ToProblem(this Error error)
    {
        ArgumentNullException.ThrowIfNull(error);

        return TypedResults.Problem(
            detail: error.Message,
            statusCode: error.Type.ToStatusCode(),
            extensions: new Dictionary<string, object?> { ["code"] = error.Code });
    }
}
