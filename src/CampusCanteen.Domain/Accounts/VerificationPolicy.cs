namespace CampusCanteen.Domain.Accounts;

/// <summary>
/// How a sign-up code works (R24, D53): how long it lasts, how long before a new one may be sent, and how many wrong
/// attempts void it. The API builds it from <c>Accounts:Verification</c>, validated at startup.
/// </summary>
public sealed record VerificationPolicy(TimeSpan CodeLifetime, TimeSpan ResendAfter, int MaxAttempts)
{
    /// <summary>The defaults of D53: 15 minutes, a new code after 60 s, 5 wrong attempts.</summary>
    public static VerificationPolicy Default { get; } = new(TimeSpan.FromMinutes(15), TimeSpan.FromSeconds(60), 5);
}
