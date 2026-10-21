namespace CampusCanteen.Domain.Common;

/// <summary>
/// Errors shared by every aggregate when two writers race on the same item (R5). The code is the same for every
/// store: the Sprint 1 in-memory repositories today, the EF Core <c>Version</c> token from Sprint 2 (README §9.2).
/// </summary>
public static class ConcurrencyErrors
{
    public static Error Conflict => Error.Conflict("Concurrency.Conflict", "The item was changed by another request. Reload it and try again.");
}
