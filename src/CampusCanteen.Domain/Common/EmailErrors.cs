namespace CampusCanteen.Domain.Common;

public static class EmailErrors
{
    /// <summary>The mail server refused or could not be reached (D53, 503).</summary>
    public static Error SendFailed => Error.Unavailable(
        "Email.SendFailed", "The email could not be sent. Try again in a few minutes.");
}
