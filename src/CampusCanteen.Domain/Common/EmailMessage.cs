namespace CampusCanteen.Domain.Common;

/// <summary>
/// An email to one address (D53: the sign-up code is the only one the API sends). <see cref="Body"/> is the plain text;
/// <see cref="HtmlBody"/>, when given, is the same message as HTML, sent beside it (D55). Every value in it is already
/// HTML-encoded by whoever wrote it.
/// </summary>
public sealed record EmailMessage(string To, string Subject, string Body, string? HtmlBody = null);
