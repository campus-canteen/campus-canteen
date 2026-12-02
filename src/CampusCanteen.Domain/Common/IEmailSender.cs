namespace CampusCanteen.Domain.Common;

/// <summary>
/// Sends an email (D53). The API chooses the adapter from <c>Email:Mode</c>: an SMTP server, or a pickup folder in
/// Development; the unit and integration tests use fakes. A message that cannot be sent is <see cref="EmailErrors.SendFailed"/>.
/// </summary>
public interface IEmailSender
{
    Task<Result> SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}
