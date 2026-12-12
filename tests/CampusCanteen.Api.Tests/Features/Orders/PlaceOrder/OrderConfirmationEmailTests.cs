using System.Text.RegularExpressions;

using CampusCanteen.Api.Features.Orders.PlaceOrder;

namespace CampusCanteen.Api.Tests.Features.Orders.PlaceOrder;

public class OrderConfirmationEmailTests
{
    private const string To = "ana@info.uaic.ro";

    // Thursday 10 December 2026.
    private static readonly DateOnly Day = new(2026, 12, 10);

    // The pattern PickupFolderMailbox reads a code with: no confirmation's subject may match it (D53).
    private static readonly Regex CodeWord = new(@"\b\d{6}\b");

    private static readonly OrderConfirmationEmail.Dish[] Dishes =
    [
        new("Ciorbă de legume", 2, 12.5m),
        new("Pâine", 1, 1m),
    ];

    [Theory]
    [Trait("Decision", "D63")]
    [InlineData("en", "Your CampusCanteen order for Thursday 10 December 2026", "Hello Ana Pop,", "Day: Thursday 10 December 2026", "Pickup: 12:00–12:15", "2 × Ciorbă de legume: 25.00 RON", "Total: 26.00 RON", "You can change or cancel it in the app until 10:00 on that day.")]
    [InlineData("ro", "Comanda ta CampusCanteen pentru joi, 10 decembrie 2026", "Bună, Ana Pop,", "Ziua: joi, 10 decembrie 2026", "Ridicare: 12:00–12:15", "2 × Ciorbă de legume: 25,00 RON", "Total: 26,00 RON", "O poți modifica sau anula în aplicație până la ora 10:00 în acea zi.")]
    [InlineData("fr", "Votre commande CampusCanteen du jeudi 10 décembre 2026", "Bonjour Ana Pop,", "Jour : jeudi 10 décembre 2026", "Retrait : 12:00–12:15", "2 × Ciorbă de legume : 25,00 RON", "Total : 26,00 RON", "Vous pouvez la modifier ou l’annuler dans l’application jusqu’à 10:00 ce jour-là.")]
    public void Given_ALanguage_When_CreatingTheEmail_Then_ItSaysTheDayTheWindowTheDishesAndTheTotalInIt(
        string language, string subject, string hello, string day, string pickup, string line, string total, string change)
    {
        var mail = Create("Ana Pop", Dishes, language);

        mail.To.Should().Be(To);
        mail.Subject.Should().Be(subject);
        mail.Body.Should().StartWith(hello).And.Contain(day).And.Contain(pickup).And.Contain(line).And.Contain(total)
            .And.EndWith(change);
        mail.HtmlBody.Should().Contain($"<html lang=\"{language}\">").And.Contain(change).And.NotContain("<a ")
            .And.NotContain("<img");
    }

    [Theory]
    [Trait("Decision", "D57")]
    [InlineData(null)]
    [InlineData("de")]
    public void Given_NoOrAnUnknownLanguage_When_CreatingTheEmail_Then_ItIsInEnglish(string? language)
    {
        var mail = Create("Ana Pop", Dishes, language);

        mail.Subject.Should().Be("Your CampusCanteen order for Thursday 10 December 2026");
    }

    [Theory]
    [Trait("Decision", "D63")]
    [InlineData(2026, 1, 31)]
    [InlineData(2027, 6, 30)]
    [InlineData(2027, 12, 31)]
    public void Given_AnyDay_When_CreatingTheEmail_Then_TheSubjectHasNoSixDigitWordThePickupFolderWouldTakeForACode(
        int year, int month, int day)
    {
        var mail = OrderConfirmationEmail.Create(new OrderConfirmationEmail.Confirmation(
            To, "Ana Pop", new DateOnly(year, month, day), new TimeOnly(12, 0), new TimeOnly(12, 15), Dishes, new TimeOnly(10, 0), "en"));

        CodeWord.IsMatch(mail.Subject).Should().BeFalse();
    }

    [Fact]
    [Trait("Decision", "D63")]
    public void Given_MarkupInANameOrADish_When_CreatingTheEmail_Then_TheHtmlEncodesItAndKeepsRomanianLetters()
    {
        var mail = Create("Ana <b>Pop</b>", [new OrderConfirmationEmail.Dish("Mici & cartofi \"<i>\"", 1, 20m)], "ro");

        mail.HtmlBody.Should().Contain("Bună, Ana &lt;b&gt;Pop&lt;/b&gt;,")
            .And.Contain("Mici &amp; cartofi &quot;&lt;i&gt;&quot;")
            .And.NotContain("<b>").And.NotContain("<i>");
    }

    [Fact]
    [Trait("Decision", "D63")]
    public void Given_RomanianAndFrenchLetters_When_CreatingTheEmail_Then_TheHtmlKeepsThemAsLetters()
    {
        var mail = Create("Ștefan Bîrlă", Dishes, "fr");

        mail.HtmlBody.Should().Contain("Bonjour Ștefan Bîrlă,").And.Contain("Ciorbă de legume").And.Contain("décembre")
            .And.NotContain("&#");
    }

    private static EmailMessage Create(string name, IReadOnlyList<OrderConfirmationEmail.Dish> dishes, string? language) =>
        OrderConfirmationEmail.Create(new OrderConfirmationEmail.Confirmation(
            To, name, Day, new TimeOnly(12, 0), new TimeOnly(12, 15), dishes, new TimeOnly(10, 0), language));
}
