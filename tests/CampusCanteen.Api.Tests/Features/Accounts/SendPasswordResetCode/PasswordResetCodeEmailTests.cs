using System.Text.RegularExpressions;

using CampusCanteen.Api.Features.Accounts.SendPasswordResetCode;

namespace CampusCanteen.Api.Tests.Features.Accounts.SendPasswordResetCode;

public class PasswordResetCodeEmailTests
{
    private const string To = "ana@info.uaic.ro";
    private const string Code = "123456";

    // The pattern PickupFolderMailbox reads the code with: every subject must still match it (D53, D57).
    private static readonly Regex CodeWord = new(@"\b\d{6}\b");

    [Theory]
    [Trait("Rule", "R25")]
    [InlineData("en", "Your CampusCanteen password reset code: 123456", "Your CampusCanteen password reset code is 123456.", "within 15 minutes.", "your password does not change without the code.")]
    [InlineData("ro", "Codul tău de resetare a parolei CampusCanteen: 123456", "Codul tău de resetare a parolei în CampusCanteen este 123456.", "în cel mult 15 minute.", "fără cod parola nu se schimbă.")]
    [InlineData("fr", "Votre code de réinitialisation CampusCanteen : 123456", "Votre code de réinitialisation du mot de passe CampusCanteen est 123456.", "dans un délai de 15 minutes.", "votre mot de passe ne change pas sans le code.")]
    public void Given_ALanguage_When_CreatingTheEmail_Then_ItIsInItEndsTheSubjectWithTheCodeAndSaysItCanBeIgnored(
        string language, string subject, string intro, string within, string ignore)
    {
        var mail = PasswordResetCodeEmail.Create(To, Code, 15, language);

        mail.To.Should().Be(To);
        mail.Subject.Should().Be(subject).And.EndWith(Code);
        CodeWord.Match(mail.Subject).Value.Should().Be(Code);
        mail.Body.Should().StartWith(intro).And.Contain(within).And.EndWith(ignore);
        mail.HtmlBody.Should().Contain($"<html lang=\"{language}\">").And.Contain(">123456</p>").And.Contain(ignore)
            .And.NotContain("<a ").And.NotContain("<img");
    }

    [Theory]
    [Trait("Decision", "D57")]
    [InlineData(null)]
    [InlineData("de")]
    public void Given_NoOrAnUnknownLanguage_When_CreatingTheEmail_Then_ItIsInEnglish(string? language)
    {
        var mail = PasswordResetCodeEmail.Create(To, Code, 15, language);

        mail.Subject.Should().Be("Your CampusCanteen password reset code: 123456");
    }
}
