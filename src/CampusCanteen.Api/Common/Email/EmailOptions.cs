namespace CampusCanteen.Api.Common.Email;

/// <summary>How the API sends email (D53).</summary>
public enum EmailMode
{
    /// <summary>Through the SMTP server of <c>Email:Smtp</c>; what <c>appsettings.json</c> asks for.</summary>
    Smtp,

    /// <summary>Each message written as a file to <c>Email:PickupDirectory</c>; Development only.</summary>
    PickupFolder,
}

/// <summary>The <c>Email</c> section (D53). Validated at startup (<see cref="IsValid"/>).</summary>
public sealed class EmailOptions
{
    public const string SectionName = "Email";

    public EmailMode Mode { get; init; } = EmailMode.Smtp;

    /// <summary>The sender, as a mail header writes it (<c>CampusCanteen &lt;no-reply@…&gt;</c>).</summary>
    public string From { get; init; } = "";

    /// <summary>For <see cref="EmailMode.PickupFolder"/>: the folder, relative to the API's content root or absolute.</summary>
    public string PickupDirectory { get; init; } = "";

    public SmtpSettings Smtp { get; init; } = new();

    /// <summary>A sender always; for SMTP a host and a port; for the pickup folder a folder.</summary>
    public bool IsValid() =>
        !string.IsNullOrWhiteSpace(From)
        && Mode switch
        {
            EmailMode.Smtp => !string.IsNullOrWhiteSpace(Smtp.Host) && Smtp.Port is > 0 and <= 65535,
            EmailMode.PickupFolder => !string.IsNullOrWhiteSpace(PickupDirectory),
            _ => false,
        };
}

/// <summary><c>Email:Smtp</c>. The password comes from user secrets or the environment (<c>Email__Smtp__Password</c>), never a committed file.</summary>
public sealed class SmtpSettings
{
    public string Host { get; init; } = "";

    public int Port { get; init; } = 587;

    public bool EnableSsl { get; init; } = true;

    public string UserName { get; init; } = "";

    public string Password { get; init; } = "";
}
