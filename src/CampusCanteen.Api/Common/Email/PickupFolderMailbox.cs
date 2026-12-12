using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

using CampusCanteen.Domain.Common;

namespace CampusCanteen.Api.Common.Email;

/// <summary>
/// Development's email (D53): each message is a <c>.eml</c> file in one folder, named so that the newest sorts last,
/// and the last sign-up code sent to an address can be read back (<c>GET /api/v1/dev/mail/latest-code</c>, for Newman
/// and the end-to-end tests, which cannot read the folder themselves). Never used outside Development.
/// </summary>
public sealed partial class PickupFolderMailbox(string directory, string from, TimeProvider time) : IEmailSender
{
    public string Directory { get; } = directory;

    public async Task<Result> SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        var now = time.GetUtcNow();
        var text = new StringBuilder()
            .Append(CultureInfo.InvariantCulture, $"From: {from}\r\n")
            .Append(CultureInfo.InvariantCulture, $"To: {message.To}\r\n")
            .Append(CultureInfo.InvariantCulture, $"Subject: {message.Subject}\r\n")
            .Append(CultureInfo.InvariantCulture, $"Date: {now:R}\r\n")
            .Append("Content-Type: text/plain; charset=utf-8\r\n\r\n")
            .Append(message.Body.ReplaceLineEndings("\r\n"))
            .ToString();

        System.IO.Directory.CreateDirectory(Directory);
        var name = $"{now.UtcTicks:D19}-{Guid.CreateVersion7():N}.eml";
        await File.WriteAllTextAsync(Path.Combine(Directory, name), text, cancellationToken);
        return Result.Success();
    }

    /// <summary>The last code sent to <paramref name="recipient"/> (any case) and when, or <c>null</c> when none was.</summary>
    public LatestCode? LatestCodeFor(string recipient)
    {
        ArgumentNullException.ThrowIfNull(recipient);
        if (!System.IO.Directory.Exists(Directory))
        {
            return null;
        }

        var files = System.IO.Directory.GetFiles(Directory, "*.eml").Order(StringComparer.Ordinal).Reverse();
        foreach (var file in files)
        {
            var headers = ReadHeaders(file);
            if (string.Equals(headers.GetValueOrDefault("To")?.Trim(), recipient.Trim(), StringComparison.OrdinalIgnoreCase)
                && CodePattern().Match(headers.GetValueOrDefault("Subject") ?? "") is { Success: true } match)
            {
                var sentAt = DateTimeOffset.Parse(headers["Date"], CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
                return new LatestCode(headers["To"].Trim(), match.Value, sentAt.UtcDateTime);
            }
        }

        return null;
    }

    private static Dictionary<string, string> ReadHeaders(string file)
    {
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in File.ReadLines(file).TakeWhile(line => line.Length > 0))
        {
            var colon = line.IndexOf(':', StringComparison.Ordinal);
            if (colon > 0)
            {
                headers[line[..colon]] = line[(colon + 1)..].Trim();
            }
        }

        return headers;
    }

    [GeneratedRegex(@"\b\d{6}\b")]
    private static partial Regex CodePattern();
}

/// <summary>What the development route answers: the address, the code and when it was sent (UTC).</summary>
public sealed record LatestCode(string To, string Code, DateTime SentAt);
