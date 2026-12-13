namespace CampusCanteen.Api.Common;

/// <summary>
/// Codes for errors produced by the HTTP layer itself, before or outside a slice: a body that is not valid JSON, a
/// route that does not exist, an unexpected exception. Domain errors get their code from <see cref="ErrorHttpMapping"/>;
/// these make sure every other error response carries a <c>code</c> too (README §7).
/// </summary>
public static class RequestErrors
{
    /// <summary>The request could not be bound: invalid JSON, <c>2026-13-45</c> as a date, <c>isActive=maybe</c> (400).</summary>
    public const string MalformedCode = "Request.Malformed";

    /// <summary>The route needs a signed-in account and the request has none, or its cookie expired (401, D42).</summary>
    public const string SignInRequiredCode = "Auth.SignInRequired";

    /// <summary>The signed-in account's role may not use this route (403, D42).</summary>
    public const string ForbiddenCode = "Auth.Forbidden";

    /// <summary>No endpoint matches the route, including an id that is not a GUID on a <c>{id:guid}</c> route (404).</summary>
    public const string UnknownRouteCode = "Request.UnknownRoute";

    /// <summary>The route exists but not for this HTTP method (405).</summary>
    public const string MethodNotAllowedCode = "Request.MethodNotAllowed";

    /// <summary>The body is larger than the route takes: the webhook's 256 KB, or the server's own limit (413).</summary>
    public const string TooLargeCode = "Request.TooLarge";

    /// <summary>An unexpected exception: always a bug, never an expected failure (500).</summary>
    public const string UnexpectedCode = "Server.Unexpected";

    /// <summary>
    /// <see cref="ProblemDetailsOptions.CustomizeProblemDetails"/> hook. A problem without a <c>code</c> did not come
    /// from <see cref="ErrorHttpMapping.ToProblem"/>, so it was produced by the framework: give it the code of its status,
    /// and for a binding failure the binder's message as <c>detail</c>.
    /// </summary>
    public static void AddHttpLayerCode(ProblemDetailsContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var problem = context.ProblemDetails;
        if (problem.Extensions.ContainsKey("code"))
        {
            return;
        }

        // The status-code-pages path (unknown route, wrong method) calls this hook before Status is filled in.
        var status = problem.Status ?? context.HttpContext.Response.StatusCode;
        var code = status switch
        {
            StatusCodes.Status400BadRequest => MalformedCode,
            StatusCodes.Status401Unauthorized => SignInRequiredCode,
            StatusCodes.Status403Forbidden => ForbiddenCode,
            StatusCodes.Status404NotFound => UnknownRouteCode,
            StatusCodes.Status405MethodNotAllowed => MethodNotAllowedCode,
            StatusCodes.Status413PayloadTooLarge => TooLargeCode,
            >= StatusCodes.Status500InternalServerError => UnexpectedCode,
            _ => null,
        };
        if (code is null)
        {
            return;
        }

        problem.Extensions["code"] = code;
        if (code == MalformedCode && context.Exception is BadHttpRequestException badRequest)
        {
            problem.Detail = badRequest.Message;
        }
    }
}
