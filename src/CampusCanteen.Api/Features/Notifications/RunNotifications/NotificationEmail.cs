using CampusCanteen.Api.Common.Email;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Common;
using CampusCanteen.Domain.Notifications;

namespace CampusCanteen.Api.Features.Notifications.RunNotifications;

/// <summary>
/// A notification as an email (D70, R40), in the account's stored language (D68; English while it has none): a subject, a
/// greeting, one or two sentences, and where the choice is changed. Plain text only, no link and no image. Romanian says
/// <i>tu</i>, French <i>vous</i>, as the UI does. A dish's name is as the manager typed it. No subject holds a six-digit
/// word, so Development's <c>PickupFolderMailbox</c> never reads one as a code.
/// </summary>
public static class NotificationEmail
{
    /// <summary>One language's words for every kind; each takes the values already written in that language.</summary>
    private sealed record Words(
        Func<string, string> Hello,
        Func<string, string, (string Subject, string Text)> DishBack,
        Func<string, string, (string Subject, string Text)> Reminder,
        Func<string, (string Subject, string Text)> TopUp,
        Func<string, (string Subject, string Text)> CounterTopUp,
        Func<string, (string Subject, string Text)> CounterPayOut,
        Func<string, string?, (string Subject, string Text)> NoShow,
        string Footer);

    private static readonly Words English = new(
        name => $"Hello {name},",
        (dish, day) => ($"{dish} is back for {day}", $"{dish} has portions again for {day}. You were waiting for it: order it in the app before the cutoff, while it lasts. No portion is held for you."),
        (day, cutoff) => ($"Your cart for {day} is not ordered yet", $"your cart for {day} is saved but not ordered. Orders close at {cutoff}: place it in the app before then."),
        amount => ($"{amount} added to your CampusCanteen wallet", $"your card top-up of {amount} is in your wallet."),
        amount => ($"{amount} added to your CampusCanteen wallet", $"the counter added {amount} in cash to your wallet."),
        amount => ($"{amount} paid out from your CampusCanteen wallet", $"the counter paid your whole balance out in cash: {amount}."),
        (day, kept) => ($"Your order for {day} was not picked up", kept is null
            ? $"your order for {day} was marked as not picked up."
            : $"your order for {day} was marked as not picked up. The {kept} paid from your wallet is not refunded."),
        "You get this email because you chose it in Me, where you can turn it off.");

    private static readonly Words Romanian = new(
        name => $"Bună, {name},",
        (dish, day) => ($"{dish} e din nou disponibil pentru {day}", $"{dish} are din nou porții pentru {day}. Îl așteptai: comandă-l în aplicație înainte de ora limită, cât mai e. Nu ți se păstrează nicio porție."),
        (day, cutoff) => ($"Coșul tău pentru {day} nu e comandat încă", $"coșul tău pentru {day} e salvat, dar nu e comandat. Comenzile se închid la ora {cutoff}: plasează-l în aplicație până atunci."),
        amount => ($"{amount} adăugați în portofelul tău CampusCanteen", $"alimentarea cu cardul de {amount} e în portofelul tău."),
        amount => ($"{amount} adăugați în portofelul tău CampusCanteen", $"ghișeul a adăugat {amount} în numerar în portofelul tău."),
        amount => ($"{amount} plătiți din portofelul tău CampusCanteen", $"ghișeul ți-a plătit tot soldul în numerar: {amount}."),
        (day, kept) => ($"Comanda ta pentru {day} nu a fost ridicată", kept is null
            ? $"comanda ta pentru {day} a fost marcată ca neridicată."
            : $"comanda ta pentru {day} a fost marcată ca neridicată. Cei {kept} plătiți din portofel nu se returnează."),
        "Primești acest email pentru că l-ai ales în Profil, unde îl poți opri.");

    private static readonly Words French = new(
        name => $"Bonjour {name},",
        (dish, day) => ($"{dish} est de retour pour le {day}", $"{dish} a de nouveau des portions pour le {day}. Vous l’attendiez : commandez-le dans l’application avant l’heure limite, tant qu’il en reste. Aucune portion ne vous est réservée."),
        (day, cutoff) => ($"Votre panier du {day} n’est pas encore commandé", $"votre panier du {day} est enregistré mais pas commandé. Les commandes ferment à {cutoff} : commandez-le dans l’application d’ici là."),
        amount => ($"{amount} ajoutés à votre porte-monnaie CampusCanteen", $"votre recharge par carte de {amount} est dans votre porte-monnaie."),
        amount => ($"{amount} ajoutés à votre porte-monnaie CampusCanteen", $"le comptoir a ajouté {amount} en espèces à votre porte-monnaie."),
        amount => ($"{amount} remboursés depuis votre porte-monnaie CampusCanteen", $"le comptoir vous a remis tout votre solde en espèces : {amount}."),
        (day, kept) => ($"Votre commande du {day} n’a pas été retirée", kept is null
            ? $"votre commande du {day} a été marquée comme non retirée."
            : $"votre commande du {day} a été marquée comme non retirée. Les {kept} payés depuis votre porte-monnaie ne sont pas remboursés."),
        "Vous recevez cet email parce que vous l’avez choisi dans Profil, où vous pouvez le désactiver.");

    /// <summary>The email of <paramref name="notification"/> to <paramref name="account"/>; <paramref name="cutoff"/> is the canteen's order cutoff.</summary>
    public static EmailMessage Create(Account account, Notification notification, TimeOnly cutoff)
    {
        ArgumentNullException.ThrowIfNull(account);
        ArgumentNullException.ThrowIfNull(notification);

        var language = account.EmailLanguage(null);
        var words = EmailText.Pick(language, English, Romanian, French);
        var (subject, text) = Say(words, language, notification, cutoff);

        // "\n" on every machine; the MIME writer turns line ends into the CRLF email needs.
        string[] lines = [words.Hello(account.Name), text, "", words.Footer];
        return new EmailMessage(account.Email, subject, string.Join('\n', lines));
    }

    private static (string Subject, string Text) Say(Words words, string? language, Notification notification, TimeOnly cutoff)
    {
        var day = notification.MenuDate is { } date ? EmailDates.Day(language, date) : string.Empty;
        return notification.Kind switch
        {
            NotificationKind.DishBack => words.DishBack(notification.DishName!, day),
            NotificationKind.CutoffReminder => words.Reminder(day, EmailDates.Time(cutoff)),
            NotificationKind.TopUpCredited => words.TopUp(EmailDates.Money(language, notification.Amount!.Value)),
            NotificationKind.CounterTopUp => words.CounterTopUp(EmailDates.Money(language, notification.Amount!.Value)),
            NotificationKind.CounterPayOut => words.CounterPayOut(EmailDates.Money(language, notification.Amount!.Value)),
            // NoShowRecorded, the last kind: Notification's factories make no other (D70).
            _ => words.NoShow(day, notification.Amount is { } kept ? EmailDates.Money(language, kept) : null),
        };
    }
}
