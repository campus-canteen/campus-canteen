using CampusCanteen.Api.Common.Email;

using MimeKit;

namespace CampusCanteen.Api.Tests.Common.Email;

/// <summary>The message the SMTP adapter sends (D55), built without a server.</summary>
public sealed class MimeMessageFactoryTests
{
    private static readonly MailboxAddress From = MailboxAddress.Parse("CampusCanteen <campuscanteen@example.com>");
    private static readonly DateTimeOffset Date = TestClock.MondayMorning().GetUtcNow();

    [Fact]
    public void Given_AnEmailWithText_When_Building_Then_HasTheHeadersAndTheTextOnly()
    {
        var email = new EmailMessage("ana@info.uaic.ro", "Your CampusCanteen code: 123456", "Your code is 123456.");

        using var mime = MimeMessageFactory.Create(email, From, Date);

        mime.From.Mailboxes.Should().ContainSingle().Which.Address.Should().Be("campuscanteen@example.com");
        mime.To.Mailboxes.Should().ContainSingle().Which.Address.Should().Be("ana@info.uaic.ro");
        mime.Subject.Should().Be("Your CampusCanteen code: 123456");
        mime.Date.Should().Be(Date);
        mime.MessageId.Should().EndWith("@example.com");
        mime.Headers["Auto-Submitted"].Should().Be("auto-generated");
        mime.Body.Should().BeOfType<TextPart>().Which.IsPlain.Should().BeTrue();
        mime.TextBody.Should().Be("Your code is 123456.");
        mime.HtmlBody.Should().BeNull();
    }

    [Fact]
    public void Given_AnEmailWithTextAndHtml_When_Building_Then_SendsBothAsAlternatives()
    {
        var email = new EmailMessage("ana@info.uaic.ro", "Your CampusCanteen code: 123456", "Your code is 123456.", "<p>123456</p>");

        using var mime = MimeMessageFactory.Create(email, From, Date);

        mime.Body.Should().BeOfType<MultipartAlternative>().Which.Should().HaveCount(2);
        mime.TextBody.Should().Be("Your code is 123456.");
        mime.HtmlBody.Should().Be("<p>123456</p>");
    }
}
