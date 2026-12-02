using CampusCanteen.Domain.Common;

using MimeKit;
using MimeKit.Utils;

namespace CampusCanteen.Api.Common.Email;

/// <summary>
/// The message the SMTP adapter sends (D55), built without a server so it can be tested alone: the text, and the HTML
/// beside it as <c>multipart/alternative</c> when the email has one; a <c>Message-ID</c> on the sender's domain; and
/// <c>Auto-Submitted: auto-generated</c> (RFC 3834), so an out-of-office reply never answers it.
/// </summary>
public static class MimeMessageFactory
{
    public static MimeMessage Create(EmailMessage message, MailboxAddress from, DateTimeOffset date)
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(from);

        var mime = new MimeMessage
        {
            Subject = message.Subject,
            Date = date,
            MessageId = MimeUtils.GenerateMessageId(from.Domain),
            Body = new BodyBuilder { TextBody = message.Body, HtmlBody = message.HtmlBody }.ToMessageBody(),
        };
        mime.From.Add(from);
        mime.To.Add(MailboxAddress.Parse(message.To));
        mime.Headers.Add("Auto-Submitted", "auto-generated");
        return mime;
    }
}
