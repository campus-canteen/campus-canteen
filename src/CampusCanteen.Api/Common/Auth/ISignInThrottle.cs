namespace CampusCanteen.Api.Common.Auth;

/// <summary>
/// R30 (D62): counts wrong sign-ins per email and per client address and says when either is locked. Kept in memory,
/// so an API restart clears every count (one API instance, ADR-062).
/// </summary>
public interface ISignInThrottle
{
    /// <summary>How long until a sign-in for <paramref name="email"/> from <paramref name="address"/> may be tried; <c>null</c> when it may now.</summary>
    TimeSpan? LockedFor(string? email, string? address);

    /// <summary>Counts one wrong sign-in for the email (none for a blank one) and for the address.</summary>
    void Failed(string? email, string? address);

    /// <summary>
    /// The same lock read for the email alone: a route that checks the account's own password (R26, R37) knows no client
    /// address, and must not lock the address shared by every request that has none.
    /// </summary>
    TimeSpan? LockedFor(string? email);

    /// <summary>Counts one wrong password for the email alone, as <see cref="LockedFor(string?)"/> reads it.</summary>
    void Failed(string? email);

    /// <summary>Forgets the email's wrong sign-ins: a successful sign-in, or a student's password reset (R25).</summary>
    void Clear(string email);
}
