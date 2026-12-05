using System.Text.RegularExpressions;

using CampusCanteen.Api.Features.Accounts.SendRegistrationCode;

namespace CampusCanteen.Api.Tests.Features.Accounts.SendRegistrationCode;

public class SignUpCodeEmailTests
{
    private const string To = "ana@info.uaic.ro";
    private const string Code = "123456";

    // The pattern PickupFolderMailbox reads the code with: every subject must still match it (D53, D57).
    private static readonly Regex CodeWord = new(@"\b\d{6}\b");

    [Theory]
    [Trait("Decision", "D57")]
    [InlineData("en", "Your CampusCanteen code: 123456", "Your CampusCanteen sign-up code is 123456.", "within 15 minutes.")]
    [InlineData("ro", "Codul tău CampusCanteen: 123456", "Codul tău de înscriere în CampusCanteen este 123456.", "în cel mult 15 minute.")]
    [InlineData("fr", "Votre code CampusCanteen : 123456", "Votre code d’inscription à CampusCanteen est 123456.", "dans un délai de 15 minutes.")]
    public void Given_ALanguage_When_CreatingTheEmail_Then_SubjectTextAndHtmlAreInItAndTheSubjectHoldsTheCode(
        string language, string subject, string intro, string within)
    {
        var mail = SignUpCodeEmail.Create(To, Code, 15, language);

        mail.To.Should().Be(To);
        mail.Subject.Should().Be(subject);
        CodeWord.Match(mail.Subject).Value.Should().Be(Code);
        mail.Body.Should().StartWith(intro).And.Contain(within);
        mail.HtmlBody.Should().Contain($"<html lang=\"{language}\">").And.Contain(">123456</p>").And.Contain(within)
            .And.NotContain("<a ").And.NotContain("<img");
    }

    [Theory]
    [Trait("Decision", "D57")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("de")]
    [InlineData("en-GB")]
    public void Given_NoOrAnUnknownLanguage_When_CreatingTheEmail_Then_ItIsInEnglish(string? language)
    {
        var mail = SignUpCodeEmail.Create(To, Code, 15, language);

        mail.Subject.Should().Be("Your CampusCanteen code: 123456");
        mail.HtmlBody.Should().Contain("<html lang=\"en\">");
    }

    [Theory]
    [InlineData(" RO ", "ro")]
    [InlineData("Fr", "fr")]
    public void Given_ALanguageInAnotherCaseOrWithSpaces_When_CreatingTheEmail_Then_ItIsStillRecognised(string language, string lang)
    {
        SignUpCodeEmail.Create(To, Code, 15, language).HtmlBody.Should().Contain($"<html lang=\"{lang}\">");
    }

    [Theory]
    [InlineData("ro", 1, "în cel mult 1 minut.")]
    [InlineData("ro", 0, "în cel mult 0 minute.")]
    [InlineData("ro", 19, "în cel mult 19 minute.")]
    [InlineData("ro", 20, "în cel mult 20 de minute.")]
    [InlineData("ro", 100, "în cel mult 100 de minute.")]
    [InlineData("ro", 101, "în cel mult 101 minute.")]
    [InlineData("fr", 1, "dans un délai de 1 minute.")]
    [InlineData("fr", 2, "dans un délai de 2 minutes.")]
    [InlineData("en", 1, "within 1 minute.")]
    public void Given_ALifetime_When_CreatingTheEmail_Then_TheMinutesTakeTheLanguagesForm(string language, int minutes, string within)
    {
        var mail = SignUpCodeEmail.Create(To, Code, minutes, language);

        mail.Body.Should().Contain(within);
        mail.HtmlBody.Should().Contain(within);
    }
}
