using System.Globalization;

namespace CampusCanteen.Api.Common.Email;

/// <summary>
/// How an email writes a day, a time and an amount (D63, D70), the same on every machine: day and month names are written
/// here, never taken from a culture. English <i>Monday 2 November 2026</i>, Romanian <i>luni, 2 noiembrie 2026</i>,
/// French <i>lundi 2 novembre 2026</i>; any other language is English (<see cref="EmailText.Pick"/>).
/// </summary>
public static class EmailDates
{
    private static readonly string[] EnglishDays = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"];
    private static readonly string[] EnglishMonths = ["January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"];
    private static readonly string[] RomanianDays = ["duminică", "luni", "marți", "miercuri", "joi", "vineri", "sâmbătă"];
    private static readonly string[] RomanianMonths = ["ianuarie", "februarie", "martie", "aprilie", "mai", "iunie", "iulie", "august", "septembrie", "octombrie", "noiembrie", "decembrie"];
    private static readonly string[] FrenchDays = ["dimanche", "lundi", "mardi", "mercredi", "jeudi", "vendredi", "samedi"];
    private static readonly string[] FrenchMonths = ["janvier", "février", "mars", "avril", "mai", "juin", "juillet", "août", "septembre", "octobre", "novembre", "décembre"];

    /// <summary>The day written out in <paramref name="language"/>.</summary>
    public static string Day(string? language, DateOnly date) => EmailText.Pick(
        language,
        $"{EnglishDays[(int)date.DayOfWeek]} {date.Day} {EnglishMonths[date.Month - 1]} {date.Year}",
        $"{RomanianDays[(int)date.DayOfWeek]}, {date.Day} {RomanianMonths[date.Month - 1]} {date.Year}",
        $"{FrenchDays[(int)date.DayOfWeek]} {date.Day} {FrenchMonths[date.Month - 1]} {date.Year}");

    /// <summary>A time as <c>HH:mm</c>, in every language.</summary>
    public static string Time(TimeOnly time) => time.ToString("HH:mm", CultureInfo.InvariantCulture);

    /// <summary>An amount in RON with 2 decimals, the decimal separator of <paramref name="language"/> (a comma in Romanian and French).</summary>
    public static string Money(string? language, decimal amount) =>
        $"{amount.ToString("0.00", CultureInfo.InvariantCulture).Replace(".", EmailText.Pick(language, ".", ",", ","), StringComparison.Ordinal)} RON";
}
