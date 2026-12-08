using CampusCanteen.Domain.Accounts;

using Microsoft.Extensions.Options;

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

    /// <summary>Forgets the email's wrong sign-ins: a successful sign-in, or a student's password reset (R25).</summary>
    void Clear(string email);
}

/// <summary>
/// The sliding window of R30: an email or an address is locked while it has at least its limit of wrong sign-ins
/// within the last <see cref="CanteenOptions.SignInLockMinutes"/>, so a lock ends when enough of them are that old.
/// A refused sign-in is not counted (the handler checks the lock first), so a lock is never made longer by trying.
/// </summary>
public sealed class SignInThrottle(TimeProvider time, IOptions<CanteenOptions> options) : ISignInThrottle
{
    /// <summary>The one key of every request without a known address (TestServer's): they share one count.</summary>
    private const string UnknownAddress = "";

    private readonly Lock _gate = new();
    private readonly Dictionary<string, List<DateTimeOffset>> _byEmail = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<DateTimeOffset>> _byAddress = new(StringComparer.Ordinal);
    private readonly int _perEmail = options.Value.SignInFailuresPerEmail;
    private readonly int _perAddress = options.Value.SignInFailuresPerAddress;
    private readonly TimeSpan _window = TimeSpan.FromMinutes(options.Value.SignInLockMinutes);
    private DateTimeOffset _nextSweep = DateTimeOffset.MinValue;

    public TimeSpan? LockedFor(string? email, string? address)
    {
        lock (_gate)
        {
            var now = time.GetUtcNow();
            var byEmail = EmailKey(email) is { } key ? Wait(_byEmail, key, _perEmail, now) : TimeSpan.Zero;
            var byAddress = Wait(_byAddress, AddressKey(address), _perAddress, now);
            var wait = byEmail > byAddress ? byEmail : byAddress;
            return wait > TimeSpan.Zero ? wait : null;
        }
    }

    public void Failed(string? email, string? address)
    {
        lock (_gate)
        {
            var now = time.GetUtcNow();
            Sweep(now);
            if (EmailKey(email) is { } key)
            {
                Add(_byEmail, key, now);
            }

            Add(_byAddress, AddressKey(address), now);
        }
    }

    public void Clear(string email)
    {
        lock (_gate)
        {
            if (EmailKey(email) is { } key)
            {
                _byEmail.Remove(key);
            }
        }
    }

    /// <summary>The same key for every spelling of one email, as the accounts store it.</summary>
    private static string? EmailKey(string? email) =>
        string.IsNullOrWhiteSpace(email) ? null : Account.NormalizeEmail(email);

    private static string AddressKey(string? address) => address ?? UnknownAddress;

    private static void Add(Dictionary<string, List<DateTimeOffset>> counts, string key, DateTimeOffset now)
    {
        if (!counts.TryGetValue(key, out var failures))
        {
            failures = [];
            counts[key] = failures;
        }

        failures.Add(now);
    }

    /// <summary>
    /// Drops the failures older than the window; then, at or above the limit, the time until enough of the rest are
    /// that old for the count to fall below it.
    /// </summary>
    private TimeSpan Wait(Dictionary<string, List<DateTimeOffset>> counts, string key, int limit, DateTimeOffset now)
    {
        if (!counts.TryGetValue(key, out var failures))
        {
            return TimeSpan.Zero;
        }

        failures.RemoveAll(failed => failed <= now - _window);
        return failures.Count < limit ? TimeSpan.Zero : failures[failures.Count - limit] + _window - now;
    }

    /// <summary>At most once a window, forgets every key with no failure inside it, so the memory stays small.</summary>
    private void Sweep(DateTimeOffset now)
    {
        if (now < _nextSweep)
        {
            return;
        }

        _nextSweep = now + _window;
        foreach (var counts in new[] { _byEmail, _byAddress })
        {
            foreach (var key in counts.Where(entry => entry.Value.TrueForAll(failed => failed <= now - _window)).Select(entry => entry.Key).ToList())
            {
                counts.Remove(key);
            }
        }
    }
}
