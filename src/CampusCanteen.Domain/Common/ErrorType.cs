namespace CampusCanteen.Domain.Common;

/// <summary>
/// Category of an expected failure. The API maps each one to a single HTTP status (README §7).
/// </summary>
public enum ErrorType
{
    /// <summary>The request itself is malformed or breaks a value rule (400).</summary>
    Validation,

    /// <summary>The addressed resource does not exist (404).</summary>
    NotFound,

    /// <summary>The request clashes with the current state: duplicates, sold out, concurrency (409).</summary>
    Conflict,

    /// <summary>The request is well formed but a business rule forbids it right now (422).</summary>
    BusinessRule,

    /// <summary>The caller could not be identified: wrong sign-in data (401, D42).</summary>
    Unauthorized,
}
