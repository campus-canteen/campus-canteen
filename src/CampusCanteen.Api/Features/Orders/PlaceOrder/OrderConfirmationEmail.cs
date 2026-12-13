using System.Globalization;

using CampusCanteen.Api.Common.Email;
using CampusCanteen.Domain.Common;

namespace CampusCanteen.Api.Features.Orders.PlaceOrder;

/// <summary>
/// The email confirming a placed order (D63), in the language the student's page shows (D57): the day, the pickup
/// window, each dish with its quantity and amount, the total in RON, and until when the order can be changed or
/// cancelled. Text plus the same words as HTML, with no link and no image. Romanian says <i>tu</i>, French <i>vous</i>, as
/// the UI does. The subject holds no six-digit word, so Development's <c>PickupFolderMailbox</c> never reads it as a
/// code. Day and month names are written here, not taken from a culture, so the text is the same on every machine.
/// </summary>
public static class OrderConfirmationEmail
{
    /// <summary>One dish of the order: its name, how many, and its price for one.</summary>
    public sealed record Dish(string Name, int Quantity, decimal UnitPrice);

    /// <summary>
    /// What one confirmation says: to whom (<paramref name="Recipient"/>, the student's email, and their name), the day, the
    /// pickup window, the dishes, the cutoff of the day (until when it can change) and the language of the student's page.
    /// </summary>
    public sealed record Confirmation(
        string Recipient,
        string Name,
        DateOnly Day,
        TimeOnly PickupStart,
        TimeOnly PickupEnd,
        IReadOnlyList<Dish> Dishes,
        TimeOnly Cutoff,
        string? Language);

    /// <summary>The texts the HTML part shows, already written in the language.</summary>
    private sealed record HtmlParts(string Name, string Date, string Window, IReadOnlyList<Dish> Dishes, string Total, string Change);

    /// <summary>One language's words. <paramref name="Colon"/> is what follows a label (French puts a no-break space before it).</summary>
    private sealed record Words(
        string Lang,
        Func<DateOnly, string> Date,
        Func<string, string> Subject,
        Func<string, string> Hello,
        string Placed,
        string Day,
        string Pickup,
        string Total,
        Func<string, string> Change,
        string Colon,
        string DecimalSeparator);

    private static readonly string[] EnglishDays = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"];
    private static readonly string[] EnglishMonths = ["January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"];
    private static readonly string[] RomanianDays = ["duminică", "luni", "marți", "miercuri", "joi", "vineri", "sâmbătă"];
    private static readonly string[] RomanianMonths = ["ianuarie", "februarie", "martie", "aprilie", "mai", "iunie", "iulie", "august", "septembrie", "octombrie", "noiembrie", "decembrie"];
    private static readonly string[] FrenchDays = ["dimanche", "lundi", "mardi", "mercredi", "jeudi", "vendredi", "samedi"];
    private static readonly string[] FrenchMonths = ["janvier", "février", "mars", "avril", "mai", "juin", "juillet", "août", "septembre", "octobre", "novembre", "décembre"];

    private static readonly Words English = new(
        "en",
        date => $"{EnglishDays[(int)date.DayOfWeek]} {date.Day} {EnglishMonths[date.Month - 1]} {date.Year}",
        date => $"Your CampusCanteen order for {date}",
        name => $"Hello {name},",
        "your order is placed.",
        "Day",
        "Pickup",
        "Total",
        cutoff => $"You can change or cancel it in the app until {cutoff} on that day.",
        ": ",
        ".");

    private static readonly Words Romanian = new(
        "ro",
        date => $"{RomanianDays[(int)date.DayOfWeek]}, {date.Day} {RomanianMonths[date.Month - 1]} {date.Year}",
        date => $"Comanda ta CampusCanteen pentru {date}",
        name => $"Bună, {name},",
        "comanda ta a fost plasată.",
        "Ziua",
        "Ridicare",
        "Total",
        cutoff => $"O poți modifica sau anula în aplicație până la ora {cutoff} în acea zi.",
        ": ",
        ",");

    private static readonly Words French = new(
        "fr",
        date => $"{FrenchDays[(int)date.DayOfWeek]} {date.Day} {FrenchMonths[date.Month - 1]} {date.Year}",
        date => $"Votre commande CampusCanteen du {date}",
        name => $"Bonjour {name},",
        "votre commande est enregistrée.",
        "Jour",
        "Retrait",
        "Total",
        cutoff => $"Vous pouvez la modifier ou l’annuler dans l’application jusqu’à {cutoff} ce jour-là.",
        " : ",
        ",");

    public static EmailMessage Create(Confirmation confirmation)
    {
        ArgumentNullException.ThrowIfNull(confirmation);
        ArgumentNullException.ThrowIfNull(confirmation.Name);
        ArgumentNullException.ThrowIfNull(confirmation.Dishes);

        var (name, dishes) = (confirmation.Name, confirmation.Dishes);
        var words = EmailText.Pick(confirmation.Language, English, Romanian, French);
        var date = words.Date(confirmation.Day);
        var window = $"{Time(confirmation.PickupStart)}–{Time(confirmation.PickupEnd)}";
        var total = Money(dishes.Sum(dish => dish.Quantity * dish.UnitPrice), words);
        var change = words.Change(Time(confirmation.Cutoff));

        // "\n" on every machine; the MIME writer turns line ends into the CRLF email needs.
        string[] lines =
        [
            words.Hello(name),
            words.Placed,
            "",
            $"{words.Day}{words.Colon}{date}",
            $"{words.Pickup}{words.Colon}{window}",
            "",
            .. dishes.Select(dish => $"{dish.Quantity} × {dish.Name}{words.Colon}{Money(dish.Quantity * dish.UnitPrice, words)}"),
            $"{words.Total}{words.Colon}{total}",
            "",
            change,
        ];

        var html = Html(words, new HtmlParts(name, date, window, dishes, total, change));
        return new EmailMessage(confirmation.Recipient, words.Subject(date), string.Join('\n', lines), html);
    }

    /// <summary>The same words as HTML (D55): a small table of the dishes, nothing else. Every name a person chose is encoded.</summary>
    private static string Html(Words words, HtmlParts parts)
    {
        var (name, date, window, dishes, total, change) = parts;
        var rows = string.Join('\n', dishes.Select(dish =>
            $"""<tr><td style="padding: 2px 8px 2px 0;">{dish.Quantity} ×</td><td style="padding: 2px 16px 2px 0;">{EmailText.Html(dish.Name)}</td><td style="padding: 2px 0; text-align: right;">{Money(dish.Quantity * dish.UnitPrice, words)}</td></tr>"""));

        return $"""
            <!DOCTYPE html>
            <html lang="{words.Lang}">
            <body style="font-family: Arial, Helvetica, sans-serif; color: #1f2933;">
            <p>{EmailText.Html(words.Hello(name))}<br>{words.Placed}</p>
            <p>{words.Day}{words.Colon}<strong>{date}</strong><br>{words.Pickup}{words.Colon}<strong>{window}</strong></p>
            <table style="border-collapse: collapse;">
            {rows}
            <tr><td></td><td style="padding: 6px 16px 2px 0; font-weight: bold;">{words.Total}</td><td style="padding: 6px 0 2px 0; text-align: right; font-weight: bold;">{total}</td></tr>
            </table>
            <p>{change}</p>
            </body>
            </html>
            """;
    }

    private static string Time(TimeOnly time) => time.ToString("HH:mm", CultureInfo.InvariantCulture);

    private static string Money(decimal amount, Words words) =>
        $"{amount.ToString("0.00", CultureInfo.InvariantCulture).Replace(".", words.DecimalSeparator, StringComparison.Ordinal)} RON";
}
