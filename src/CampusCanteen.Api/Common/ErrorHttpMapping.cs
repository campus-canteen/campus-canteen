using System.Globalization;

using CampusCanteen.Domain.Common;

using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Common;

/// <summary>
/// The one place where an <see cref="Error"/> becomes an HTTP response (README §7, "Error → HTTP mapping").
/// Every error is an RFC 9457 <c>ProblemDetails</c> with the error code in the <c>code</c> extension,
/// so Postman and integration tests can assert on the code and not only on the status.
/// </summary>
/// <example>
/// From <c>GetMenuItemByIdEndpoint</c>:
/// <code>
/// private static async Task&lt;Results&lt;Ok&lt;GetMenuItemByIdResponse&gt;, ProblemHttpResult&gt;&gt; HandleAsync(
///     [AsParameters] GetMenuItemByIdRequest request,
///     IQueryHandler&lt;GetMenuItemByIdQuery, GetMenuItemByIdResponse&gt; handler,
///     CancellationToken cancellationToken)
/// {
///     var result = await handler.HandleAsync(request.ToQuery(), cancellationToken);
///
///     return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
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
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.TooManyRequests => StatusCodes.Status429TooManyRequests,
        ErrorType.Unavailable => StatusCodes.Status503ServiceUnavailable,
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

    /// <summary>
    /// As <see cref="ToProblem(Error)"/>, and for an error that ends by itself (<see cref="Error.RetryAfter"/>, R30) also
    /// the <c>Retry-After</c> header in whole seconds, at least 1.
    /// </summary>
    public static ProblemHttpResult ToProblem(this Error error, HttpResponse response)
    {
        ArgumentNullException.ThrowIfNull(error);
        ArgumentNullException.ThrowIfNull(response);

        if (error.RetryAfter is { } wait)
        {
            response.Headers.RetryAfter = Math.Max(1, (int)Math.Ceiling(wait.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
        }

        return error.ToProblem();
    }
}
