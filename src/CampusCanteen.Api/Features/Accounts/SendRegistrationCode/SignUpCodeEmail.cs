using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Domain.Common;

namespace CampusCanteen.Api.Features.Accounts.SendRegistrationCode;

/// <summary>
/// The sign-up code's email (D53, D55) in the language the student's page shows (D57), written by <see cref="CodeEmail"/>.
/// Romanian says <i>tu</i>, French <i>vous</i>, as the UI does.
/// </summary>
public static class SignUpCodeEmail
{
    private static readonly CodeEmail.Words English = new(
        "en",
        code => $"Your CampusCanteen code: {code}",
        "Your CampusCanteen sign-up code is",
        minutes => $"Type it on the sign-up page within {CodeEmail.EnglishMinutes(minutes)}.",
        "If you did not sign up, ignore this email: no account is made without the code.");

    private static readonly CodeEmail.Words Romanian = new(
        "ro",
        code => $"Codul tău CampusCanteen: {code}",
        "Codul tău de înscriere în CampusCanteen este",
        minutes => $"Introdu-l pe pagina de înscriere în cel mult {CodeEmail.RomanianMinutes(minutes)}.",
        "Dacă nu ai cerut tu acest cod, ignoră acest email: fără cod nu se creează niciun cont.");

    // French puts a no-break space before a colon, as the UI's translations do.
    private static readonly CodeEmail.Words French = new(
        "fr",
        code => $"Votre code CampusCanteen : {code}",
        "Votre code d’inscription à CampusCanteen est",
        minutes => $"Saisissez-le sur la page d’inscription dans un délai de {CodeEmail.FrenchMinutes(minutes)}.",
        "Si vous n’avez pas demandé ce code, ignorez cet e-mail : aucun compte n’est créé sans le code.");

    public static EmailMessage Create(string recipient, string code, int minutes, string? language) =>
        CodeEmail.Create(recipient, code, minutes, CodeEmail.Pick(language, English, Romanian, French));
}
