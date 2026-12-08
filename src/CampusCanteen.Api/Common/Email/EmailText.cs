namespace CampusCanteen.Api.Common.Email;

/// <summary>What every email the API writes shares (D53, D57, D63): the language picked from the page's, and HTML encoding.</summary>
public static class EmailText
{
    /// <summary><c>ro</c> and <c>fr</c> (any case, spaces trimmed) pick their words; anything else, missing included, is English (D57).</summary>
    public static T Pick<T>(string? language, T english, T romanian, T french) =>
        language?.Trim().ToLowerInvariant() switch
        {
            "ro" => romanian,
            "fr" => french,
            _ => english,
        };

    /// <summary>
    /// Encodes the five characters that matter in HTML text and attributes and nothing else, so a name or a dish chosen by
    /// a person cannot add markup while Romanian and French letters stay letters (<c>WebUtility.HtmlEncode</c> turns î and
    /// é into numeric entities, L6).
    /// </summary>
    public static string Html(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return text
            .Replace("&", "&amp;", StringComparison.Ordinal)
            .Replace("<", "&lt;", StringComparison.Ordinal)
            .Replace(">", "&gt;", StringComparison.Ordinal)
            .Replace("\"", "&quot;", StringComparison.Ordinal)
            .Replace("'", "&#39;", StringComparison.Ordinal);
    }
}
