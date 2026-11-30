using System.Text;

namespace CampusCanteen.Api.Common;

/// <summary>
/// A CSV file the API hands out (D51; today only the forecast log): the rules of the frontend's <c>core/export/csv.ts</c>,
/// so every export opens the same way. UTF-8 with a byte-order mark, so Excel reads ș, ț and ă; comma-separated; RFC 4180
/// quoting; CRLF line ends; text a spreadsheet would run as a formula gets a leading apostrophe (OWASP, CSV injection).
/// </summary>
public static class Csv
{
    public const string ContentType = "text/csv; charset=utf-8";

    /// <summary>The file's text, without the byte-order mark: the header, then each row, every line ended by CRLF.</summary>
    public static string Write(IReadOnlyList<string> header, IEnumerable<IReadOnlyList<string?>> rows)
    {
        ArgumentNullException.ThrowIfNull(header);
        ArgumentNullException.ThrowIfNull(rows);

        var text = new StringBuilder();
        foreach (var line in rows.Prepend(header))
        {
            text.AppendJoin(',', line.Select(Cell)).Append("\r\n");
        }

        return text.ToString();
    }

    /// <summary><paramref name="text"/> as UTF-8 bytes after the byte-order mark.</summary>
    public static byte[] ToUtf8WithBom(string text) => [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(text)];

    /// <summary>One cell: empty for <c>null</c>, guarded against formulas, then quoted when RFC 4180 needs it.</summary>
    public static string Cell(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var text = "=+-@\t\r".Contains(value[0], StringComparison.Ordinal) ? $"'{value}" : value;
        return NeedsQuotes(text) ? $"\"{text.Replace("\"", "\"\"", StringComparison.Ordinal)}\"" : text;
    }

    private static bool NeedsQuotes(string text) =>
        text.AsSpan().IndexOfAny(",\"\r\n") >= 0 || char.IsWhiteSpace(text[0]) || char.IsWhiteSpace(text[^1]);
}
