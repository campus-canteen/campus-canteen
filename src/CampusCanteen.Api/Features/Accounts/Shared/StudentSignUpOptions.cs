using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.Features.Accounts.Shared;

/// <summary>
/// The <c>Accounts</c> section's sign-up settings (D53): the email domains students sign up with (R23) and how the
/// code works (R24). Validated at startup (<see cref="IsValid"/>).
/// </summary>
public sealed class StudentSignUpOptions
{
    public const string SectionName = "Accounts";

    /// <summary>
    /// Domains without the <c>@</c> (<c>info.uaic.ro</c>). No default here: the configuration binder adds a list's items
    /// to the ones already in it, so the value lives in <c>appsettings.json</c> only.
    /// </summary>
    public IReadOnlyList<string> StudentEmailDomains { get; init; } = [];

    public VerificationSettings Verification { get; init; } = new();

    /// <summary>At least one domain, none empty or with an <c>@</c>; positive times; 1 to 10 attempts.</summary>
    public bool IsValid() =>
        StudentEmailDomains.Count > 0
        && StudentEmailDomains.All(d => !string.IsNullOrWhiteSpace(d) && !d.Contains('@', StringComparison.Ordinal))
        && Verification.CodeLifetime > TimeSpan.Zero
        && Verification.ResendAfter > TimeSpan.Zero
        && Verification.MaxAttempts is >= 1 and <= 10;

    public VerificationPolicy ToPolicy() =>
        new(Verification.CodeLifetime, Verification.ResendAfter, Verification.MaxAttempts);
}

/// <summary><c>Accounts:Verification</c>: the defaults are D53's.</summary>
public sealed class VerificationSettings
{
    public TimeSpan CodeLifetime { get; init; } = VerificationPolicy.Default.CodeLifetime;

    public TimeSpan ResendAfter { get; init; } = VerificationPolicy.Default.ResendAfter;

    public int MaxAttempts { get; init; } = VerificationPolicy.Default.MaxAttempts;
}
