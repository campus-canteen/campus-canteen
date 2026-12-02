using Microsoft.Extensions.Options;

using MimeKit;

namespace CampusCanteen.Api.Common.Email;

/// <summary>How the API sends email (D53).</summary>
public enum EmailMode
{
    /// <summary>Through the SMTP server of <c>Email:Smtp</c>; what <c>appsettings.json</c> asks for.</summary>
    Smtp,

    /// <summary>Each message written as a file to <c>Email:PickupDirectory</c>; Development only.</summary>
    PickupFolder,

    /// <summary>Through Gmail's HTTP API with OAuth2, from the account of <c>Email:Gmail</c> (D56); <c>http-live-mail</c>.</summary>
    GmailApi,
}

/// <summary>How the connection to the SMTP server is protected (D55).</summary>
public enum SmtpSecurity
{
    /// <summary>A plain connection upgraded with STARTTLS, refused if the server cannot (port 587; Gmail).</summary>
    StartTls,

    /// <summary>TLS from the first byte (port 465).</summary>
    SslOnConnect,

    /// <summary>No TLS at all: only for an SMTP server on this machine, such as the tests' own.</summary>
    None,
}

/// <summary>The <c>Email</c> section (D53, D55, D56). Checked at startup (<see cref="Problems"/>).</summary>
public sealed class EmailOptions
{
    public const string SectionName = "Email";

    public EmailMode Mode { get; init; } = EmailMode.Smtp;

    /// <summary>The sender, as a mail header writes it (<c>CampusCanteen &lt;address&gt;</c>). With Gmail, the account's own address.</summary>
    public string From { get; init; } = "";

    /// <summary>For <see cref="EmailMode.PickupFolder"/>: the folder, relative to the API's content root or absolute.</summary>
    public string PickupDirectory { get; init; } = "";

    public SmtpSettings Smtp { get; init; } = new();

    public GmailSettings Gmail { get; init; } = new();

    /// <summary>
    /// What stops these settings from sending, one sentence each naming the setting; empty when they can. A sender that
    /// is an address always; for SMTP a host, a port, a timeout, a known security and a password whenever a user name is
    /// set; for Gmail's API the OAuth client, the refresh token, the two addresses and a timeout; for the pickup folder a
    /// folder.
    /// </summary>
    public IReadOnlyList<string> Problems()
    {
        var problems = new List<string>();
        if (string.IsNullOrWhiteSpace(From))
        {
            problems.Add("Email:From is missing.");
        }
        else if (!IsAddress(From))
        {
            problems.Add("Email:From is not an email address (write it as 'Name <address>' or 'address').");
        }

        problems.AddRange(Mode switch
        {
            EmailMode.Smtp => Smtp.Problems(),
            EmailMode.GmailApi => Gmail.Problems(),
            EmailMode.PickupFolder => string.IsNullOrWhiteSpace(PickupDirectory) ? ["Email:PickupDirectory is missing."] : [],
            _ => ["Email:Mode must be Smtp, GmailApi or PickupFolder."],
        });
        return problems;
    }

    private static bool IsAddress(string value) =>
        MailboxAddress.TryParse(value, out var mailbox) && mailbox.Address.Contains('@', StringComparison.Ordinal);
}

/// <summary>
/// <c>Email:Smtp</c> (D55). The user name and password come from user secrets or the environment
/// (<c>Email__Smtp__Password</c>), never a committed file.
/// </summary>
public sealed class SmtpSettings
{
    public string Host { get; init; } = "";

    public int Port { get; init; } = 587;

    public SmtpSecurity Security { get; init; } = SmtpSecurity.StartTls;

    /// <summary>How long one email may take, connecting included, before it is <c>Email.SendFailed</c>.</summary>
    public int TimeoutSeconds { get; init; } = 15;

    public string UserName { get; init; } = "";

    public string Password { get; init; } = "";

    internal IEnumerable<string> Problems()
    {
        if (string.IsNullOrWhiteSpace(Host))
        {
            yield return "Email:Smtp:Host is missing.";
        }

        if (Port is <= 0 or > 65535)
        {
            yield return "Email:Smtp:Port must be between 1 and 65535.";
        }

        if (!Enum.IsDefined(Security))
        {
            yield return "Email:Smtp:Security must be StartTls, SslOnConnect or None.";
        }

        if (TimeoutSeconds <= 0)
        {
            yield return "Email:Smtp:TimeoutSeconds must be more than 0.";
        }

        if (!string.IsNullOrEmpty(UserName) && string.IsNullOrEmpty(Password))
        {
            yield return "Email:Smtp:Password is missing while Email:Smtp:UserName is set (put it in user secrets or Email__Smtp__Password).";
        }
    }
}

/// <summary>
/// <c>Email:Gmail</c> (D56): the OAuth client and the refresh token of the team account (user secrets, never a committed
/// file), and Google's two addresses, settings only so the tests can answer for Google.
/// </summary>
public sealed class GmailSettings
{
    public string ClientId { get; init; } = "";

    public string ClientSecret { get; init; } = "";

    public string RefreshToken { get; init; } = "";

    /// <summary>How long one email may take, the token included, before it is <c>Email.SendFailed</c>.</summary>
    public int TimeoutSeconds { get; init; } = 15;

    public Uri TokenUri { get; init; } = new("https://oauth2.googleapis.com/token");

    public Uri SendUri { get; init; } = new("https://gmail.googleapis.com/gmail/v1/users/me/messages/send");

    internal IEnumerable<string> Problems()
    {
        const string Secrets = " (put it in user secrets, README §17)";
        if (string.IsNullOrWhiteSpace(ClientId))
        {
            yield return "Email:Gmail:ClientId is missing" + Secrets + ".";
        }

        if (string.IsNullOrWhiteSpace(ClientSecret))
        {
            yield return "Email:Gmail:ClientSecret is missing" + Secrets + ".";
        }

        if (string.IsNullOrWhiteSpace(RefreshToken))
        {
            yield return "Email:Gmail:RefreshToken is missing" + Secrets + ".";
        }

        if (TimeoutSeconds <= 0)
        {
            yield return "Email:Gmail:TimeoutSeconds must be more than 0.";
        }

        if (TokenUri is not { IsAbsoluteUri: true } || SendUri is not { IsAbsoluteUri: true })
        {
            yield return "Email:Gmail:TokenUri and SendUri must be absolute addresses.";
        }
    }
}

/// <summary>Refuses to start with <see cref="EmailOptions"/> that cannot send, naming every problem.</summary>
internal sealed class EmailOptionsCheck : IValidateOptions<EmailOptions>
{
    public ValidateOptionsResult Validate(string? name, EmailOptions options)
    {
        var problems = options.Problems();
        return problems.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(problems);
    }
}
