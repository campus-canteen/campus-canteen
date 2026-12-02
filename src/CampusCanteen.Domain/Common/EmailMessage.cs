namespace CampusCanteen.Domain.Common;

/// <summary>A plain-text email to one address (D53: the sign-up code is the only one the API sends).</summary>
public sealed record EmailMessage(string To, string Subject, string Body);
