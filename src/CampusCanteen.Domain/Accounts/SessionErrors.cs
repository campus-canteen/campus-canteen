namespace CampusCanteen.Domain.Accounts;

public static class SessionErrors
{
    public static Error AccountRequired => Error.Validation("Session.AccountRequired", "An account id is required.");

    /// <summary>An unknown session, one already ended, or another account's: the same answer (R44).</summary>
    public static Error NotFound(Guid id) => Error.NotFound("Session.NotFound", $"Session '{id}' was not found.");
}
