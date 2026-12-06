using System.Globalization;
using System.Net;

using CampusCanteen.Domain.Common;

namespace CampusCanteen.Api.Features.Accounts.Shared;

/// <summary>
/// How an email that carries a 6-digit code is written (D53, D55, D57), shared by the sign-up code (<c>SignUpCodeEmail</c>,
/// R24) and the password-reset code (<c>PasswordResetCodeEmail</c>, R25): the text, the same words as HTML with the code
/// large, and the language picked from the page's (<c>ro</c>, <c>fr</c>, else English). Every subject ends with the code
/// as its own six-digit word, which is how Development's <c>PickupFolderMailbox</c> reads it back for Newman and the
/// end-to-end tests.
/// </summary>
public static class CodeEmail
{
    /// <summary>One language's words of one email: the subject (given the code), the line before the code, the time limit (given the minutes) and the line saying it can be ignored.</summary>
    public sealed record Words(
        string Lang, Func<string, string> Subject, string Intro, Func<int, string> Within, string Ignore);

    /// <summary><c>ro</c> and <c>fr</c> (any case, spaces trimmed) pick their words; anything else, missing included, is English.</summary>
    public static Words Pick(string? language, Words english, Words romanian, Words french) =>
        language?.Trim().ToLowerInvariant() switch
        {
            "ro" => romanian,
            "fr" => french,
            _ => english,
        };

    public static EmailMessage Create(string to, string code, int minutes, Words words)
    {
        ArgumentNullException.ThrowIfNull(words);

        var within = words.Within(minutes);
        var body = $"""
            {words.Intro} {code}.

            {within}

            {words.Ignore}
            """;

        // The same words as HTML (D55): the code large, nothing else (no images, links or tracking). The words are the
        // callers' own and hold no markup, so only the code is encoded (HtmlEncode would turn î, é into numeric entities).
        var html = $"""
            <!DOCTYPE html>
            <html lang="{words.Lang}">
            <body style="font-family: Arial, Helvetica, sans-serif; color: #1f2933;">
            <p>{words.Intro}</p>
            <p style="font-family: Consolas, 'Courier New', monospace; font-size: 32px; font-weight: bold; letter-spacing: 6px;">{WebUtility.HtmlEncode(code)}</p>
            <p>{within}</p>
            <p>{words.Ignore}</p>
            </body>
            </html>
            """;
        return new EmailMessage(to, words.Subject(code), body, html);
    }

    /// <summary>English counts 1 minute, then minutes.</summary>
    public static string EnglishMinutes(int minutes) => $"{Count(minutes)} {(minutes == 1 ? "minute" : "minutes")}";

    /// <summary>Romanian counts 1 minut, 2–19 minute, 20 and on "de minute" (again 101–119 without "de").</summary>
    public static string RomanianMinutes(int minutes)
    {
        var lastTwo = minutes % 100;
        return minutes == 1 ? "1 minut"
            : minutes == 0 || lastTwo is >= 1 and <= 19 ? $"{Count(minutes)} minute"
            : $"{Count(minutes)} de minute";
    }

    /// <summary>French counts 0 and 1 minute, then minutes.</summary>
    public static string FrenchMinutes(int minutes) => $"{Count(minutes)} {(minutes < 2 ? "minute" : "minutes")}";

    private static string Count(int minutes) => minutes.ToString(CultureInfo.InvariantCulture);
}
