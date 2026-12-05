using System.Globalization;
using System.Net;

using CampusCanteen.Domain.Common;

namespace CampusCanteen.Api.Features.Accounts.SendRegistrationCode;

/// <summary>
/// The sign-up code's email (D53, D55) in the language the student's page shows (D57): <c>ro</c>, <c>fr</c> or English for
/// anything else, missing included. Every subject holds the code as its own six-digit word, which is how Development's
/// <c>PickupFolderMailbox</c> reads it back for Newman and the end-to-end tests. Romanian says <i>tu</i>, French
/// <i>vous</i>, as the UI does.
/// </summary>
public static class SignUpCodeEmail
{
    private sealed record Words(
        string Lang, Func<string, string> Subject, string Intro, Func<int, string> Within, string Ignore);

    private static readonly Words English = new(
        "en",
        code => $"Your CampusCanteen code: {code}",
        "Your CampusCanteen sign-up code is",
        minutes => $"Type it on the sign-up page within {Count(minutes)} {(minutes == 1 ? "minute" : "minutes")}.",
        "If you did not sign up, ignore this email: no account is made without the code.");

    private static readonly Words Romanian = new(
        "ro",
        code => $"Codul tău CampusCanteen: {code}",
        "Codul tău de înscriere în CampusCanteen este",
        minutes => $"Introdu-l pe pagina de înscriere în cel mult {RomanianMinutes(minutes)}.",
        "Dacă nu ai cerut tu acest cod, ignoră acest email: fără cod nu se creează niciun cont.");

    // French puts a no-break space before a colon, as the UI's translations do.
    private static readonly Words French = new(
        "fr",
        code => $"Votre code CampusCanteen\u00a0: {code}",
        "Votre code d’inscription à CampusCanteen est",
        minutes => $"Saisissez-le sur la page d’inscription dans un délai de {Count(minutes)} {(minutes < 2 ? "minute" : "minutes")}.",
        "Si vous n’avez pas demandé ce code, ignorez cet e-mail\u00a0: aucun compte n’est créé sans le code.");

    public static EmailMessage Create(string to, string code, int minutes, string? language)
    {
        var words = Pick(language);
        var within = words.Within(minutes);
        var body = $"""
            {words.Intro} {code}.

            {within}

            {words.Ignore}
            """;

        // The same words as HTML (D55): the code large, nothing else (no images, links or tracking). The words are this
        // class's own and hold no markup, so only the code is encoded (HtmlEncode would turn î, é into numeric entities).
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

    private static Words Pick(string? language) => language?.Trim().ToLowerInvariant() switch
    {
        "ro" => Romanian,
        "fr" => French,
        _ => English,
    };

    private static string Count(int minutes) => minutes.ToString(CultureInfo.InvariantCulture);

    // Romanian counts 1 minut, 2–19 minute, 20 and on "de minute" (again 101–119 without "de").
    private static string RomanianMinutes(int minutes)
    {
        var lastTwo = minutes % 100;
        return minutes == 1 ? "1 minut"
            : minutes == 0 || lastTwo is >= 1 and <= 19 ? $"{Count(minutes)} minute"
            : $"{Count(minutes)} de minute";
    }
}
