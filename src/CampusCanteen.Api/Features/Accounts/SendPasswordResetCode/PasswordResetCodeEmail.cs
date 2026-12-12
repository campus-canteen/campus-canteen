using CampusCanteen.Api.Features.Accounts.Shared;
using CampusCanteen.Domain.Common;

namespace CampusCanteen.Api.Features.Accounts.SendPasswordResetCode;

/// <summary>
/// The password-reset code's email (R25, D58) in the language the student's page shows (D57), written by
/// <see cref="CodeEmail"/>: the subject ends with the code, and it says the password does not change without the code,
/// so the email can be ignored. Romanian says <i>tu</i>, French <i>vous</i>, as the UI does.
/// </summary>
public static class PasswordResetCodeEmail
{
    private static readonly CodeEmail.Words English = new(
        "en",
        code => $"Your CampusCanteen password reset code: {code}",
        "Your CampusCanteen password reset code is",
        minutes => $"Type it on the password reset page within {CodeEmail.EnglishMinutes(minutes)}.",
        "If you did not ask to reset your password, ignore this email: your password does not change without the code.");

    private static readonly CodeEmail.Words Romanian = new(
        "ro",
        code => $"Codul tău de resetare a parolei CampusCanteen: {code}",
        "Codul tău de resetare a parolei în CampusCanteen este",
        minutes => $"Introdu-l pe pagina de resetare a parolei în cel mult {CodeEmail.RomanianMinutes(minutes)}.",
        "Dacă nu ai cerut tu resetarea parolei, ignoră acest email: fără cod parola nu se schimbă.");

    // French puts a no-break space before a colon, as the UI's translations do.
    private static readonly CodeEmail.Words French = new(
        "fr",
        code => $"Votre code de réinitialisation CampusCanteen : {code}",
        "Votre code de réinitialisation du mot de passe CampusCanteen est",
        minutes => $"Saisissez-le sur la page de réinitialisation du mot de passe dans un délai de {CodeEmail.FrenchMinutes(minutes)}.",
        "Si vous n’avez pas demandé à réinitialiser votre mot de passe, ignorez cet e-mail : votre mot de passe ne change pas sans le code.");

    public static EmailMessage Create(string recipient, string code, int minutes, string? language) =>
        CodeEmail.Create(recipient, code, minutes, CodeEmail.Pick(language, English, Romanian, French));
}
