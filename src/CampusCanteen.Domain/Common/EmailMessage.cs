namespace CampusCanteen.Domain.Common;

/// <summary>
/// An email to one address: the sign-up code (D53), the password-reset code (D58) or an order's confirmation (D63). <see cref="Body"/> is the plain text;
/// <see cref="HtmlBody"/>, when given, is the same message as HTML, sent beside it (D55). Every value in it is already
/// HTML-encoded by whoever wrote it.
/// </summary>
public sealed record EmailMessage(string To, string Subject, string Body, string? HtmlBody = null);
