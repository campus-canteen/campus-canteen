namespace CampusCanteen.Domain.Accounts;

/// <summary>
/// One sign-in of an account (R44, D78, Sprint 9 item 5): the sign-in cookie carries its id, and a cookie whose session
/// is gone is refused. It ends when signed out, ended from the list, by <i>Sign out everywhere</i>, by a password change
/// (the account's other sessions) or reset, a deactivation or a role change (all of them), or after
/// <see cref="IdleLimit"/> unseen. The device is a label read from the browser, never the address.
/// </summary>
public sealed class AccountSession
{
    /// <summary>The longest device label kept; a longer one is cut.</summary>
    public const int DeviceMaxLength = 100;

    /// <summary>A session unseen this long has ended: the cookie's own sliding lifetime (14 days, ADR-042).</summary>
    public static readonly TimeSpan IdleLimit = TimeSpan.FromDays(14);

    /// <summary>How stale <see cref="LastSeenAtUtc"/> may get before a request writes it again (one write an hour at most).</summary>
    public static readonly TimeSpan SeenInterval = TimeSpan.FromHours(1);

    // Start and EF Core both use it.
    private AccountSession(Guid id, Guid accountId, string? device, DateTime signedInAtUtc, DateTime lastSeenAtUtc)
    {
        Id = id;
        AccountId = accountId;
        Device = device;
        SignedInAtUtc = signedInAtUtc;
        LastSeenAtUtc = lastSeenAtUtc;
    }

    public Guid Id { get; }

    public Guid AccountId { get; }

    /// <summary>The browser and system, such as <c>Edge · Windows</c>; <c>null</c> when they could not be told.</summary>
    public string? Device { get; }

    public DateTime SignedInAtUtc { get; }

    /// <summary>The last request seen, to within <see cref="SeenInterval"/>.</summary>
    public DateTime LastSeenAtUtc { get; }

    public static Result<AccountSession> Start(Guid accountId, string? device, DateTime nowUtc)
    {
        if (accountId == Guid.Empty)
        {
            return SessionErrors.AccountRequired;
        }

        if (nowUtc.Kind != DateTimeKind.Utc)
        {
            // A local instant would be stored as if it were UTC: a bug in the caller (as FavouriteDish).
            throw new ArgumentException($"Must be a UTC instant (Kind is {nowUtc.Kind}).", nameof(nowUtc));
        }

        return new AccountSession(Guid.CreateVersion7(), accountId, Label(device), nowUtc, nowUtc);
    }

    /// <summary>Unseen for <see cref="IdleLimit"/> or longer: the session has ended.</summary>
    public bool IsExpired(DateTime nowUtc) => nowUtc - LastSeenAtUtc >= IdleLimit;

    /// <summary>Seen <see cref="SeenInterval"/> ago or longer: this request writes <see cref="LastSeenAtUtc"/> again.</summary>
    public bool IsDueToBeSeen(DateTime nowUtc) => nowUtc - LastSeenAtUtc >= SeenInterval;

    private static string? Label(string? device)
    {
        var trimmed = device?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }

        return trimmed.Length <= DeviceMaxLength ? trimmed : trimmed[..DeviceMaxLength];
    }
}
