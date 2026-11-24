using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace CampusCanteen.Api.Common.Auth;

/// <summary>
/// The administrator's second factor (R17, ADR-042 <i>Administrator</i>): time-based one-time codes as RFC 6238 defines
/// them and every authenticator app makes them (HMAC-SHA1, 30-second steps, 6 digits). Hand-written, about the size of
/// a package's sample, so there is no dependency to keep up to date. The time comes from <see cref="TimeProvider"/>, so
/// the tests move the clock instead of waiting.
/// </summary>
public sealed class TotpCodes(TimeProvider time)
{
    public const int Digits = 6;

    public static readonly TimeSpan Step = TimeSpan.FromSeconds(30);

    /// <summary>One step either side is still accepted, for a phone whose clock is up to 30 seconds off.</summary>
    private const int AllowedDrift = 1;

    private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    /// <summary>
    /// Whether <paramref name="code"/> is the code of <paramref name="base32Secret"/> now (or one step away). No secret
    /// (an administrator stored before R17) never matches.
    /// </summary>
    public bool Verify(string? base32Secret, string? code)
    {
        if (string.IsNullOrEmpty(base32Secret))
        {
            return false;
        }

        var typed = code?.Trim().Replace(" ", string.Empty, StringComparison.Ordinal);
        if (typed is not { Length: Digits } || !typed.All(char.IsAsciiDigit))
        {
            return false;
        }

        var key = DecodeBase32(base32Secret);
        var now = CurrentStep();
        var matches = false;
        for (var step = now - AllowedDrift; step <= now + AllowedDrift; step++)
        {
            // Compared in constant time, and every step is checked, so the answer takes as long whichever one matched.
            matches |= CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(CodeAt(key, step)), Encoding.ASCII.GetBytes(typed));
        }

        return matches;
    }

    /// <summary>The code an authenticator app shows now. For tests and the end-to-end support only; the API never sends one.</summary>
    public string Current(string base32Secret)
    {
        ArgumentNullException.ThrowIfNull(base32Secret);
        return CodeAt(DecodeBase32(base32Secret), CurrentStep());
    }

    private long CurrentStep() => time.GetUtcNow().ToUnixTimeSeconds() / (long)Step.TotalSeconds;

    /// <summary>RFC 4226 HOTP of <paramref name="step"/>: HMAC-SHA1, dynamic truncation, the last 6 digits.</summary>
    [SuppressMessage(
        "Security",
        "CA5350:Do Not Use Weak Cryptographic Algorithms",
        Justification = "RFC 6238 and every authenticator app use HMAC-SHA1; SHA-1's collision weakness does not affect HMAC.")]
    private static string CodeAt(byte[] key, long step)
    {
        var counter = BitConverter.GetBytes(step);
        if (BitConverter.IsLittleEndian)
        {
            Array.Reverse(counter);
        }

        var hash = HMACSHA1.HashData(key, counter);
        var offset = hash[^1] & 0x0F;
        var binary = ((hash[offset] & 0x7F) << 24) | (hash[offset + 1] << 16) | (hash[offset + 2] << 8) | hash[offset + 3];
        return (binary % 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
    }

    /// <summary>RFC 4648 base32 without padding. The domain only stores secrets it has checked (<c>Account.Create</c>).</summary>
    private static byte[] DecodeBase32(string secret)
    {
        var bytes = new List<byte>(secret.Length * 5 / 8);
        int buffer = 0, bits = 0;
        foreach (var c in secret.TrimEnd('='))
        {
            buffer = (buffer << 5) | Base32Alphabet.IndexOf(char.ToUpperInvariant(c), StringComparison.Ordinal);
            bits += 5;
            if (bits >= 8)
            {
                bits -= 8;
                bytes.Add((byte)(buffer >> bits));
                buffer &= (1 << bits) - 1;
            }
        }

        return [.. bytes];
    }
}
