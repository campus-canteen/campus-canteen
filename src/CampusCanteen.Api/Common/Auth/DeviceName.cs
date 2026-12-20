namespace CampusCanteen.Api.Common.Auth;

/// <summary>
/// A session's device label from the browser's <c>User-Agent</c> (R44): the browser and the system, such as
/// <c>Edge · Windows</c> or <c>Safari · iPhone</c>, and nothing else of the header. Product names and a dot, the same in
/// every language; the UI words a <c>null</c> (a tool, a header it does not know) as <i>Unknown device</i>.
/// </summary>
public static class DeviceName
{
    // First match wins: Edge and Opera also say Chrome, Chrome also says Safari, Android also says Linux.
    private static readonly (string Marker, string Name)[] Browsers =
    [
        ("Edg", "Edge"),
        ("OPR/", "Opera"),
        ("SamsungBrowser", "Samsung Internet"),
        ("Firefox/", "Firefox"),
        ("FxiOS", "Firefox"),
        ("CriOS", "Chrome"),
        ("Chrome/", "Chrome"),
        ("Safari/", "Safari"),
    ];

    private static readonly (string Marker, string Name)[] Systems =
    [
        ("iPhone", "iPhone"),
        ("iPad", "iPad"),
        ("Android", "Android"),
        ("Windows", "Windows"),
        ("Macintosh", "macOS"),
        ("CrOS", "ChromeOS"),
        ("Linux", "Linux"),
    ];

    public static string? From(string? userAgent)
    {
        if (string.IsNullOrWhiteSpace(userAgent))
        {
            return null;
        }

        var browser = Find(Browsers, userAgent);
        var system = Find(Systems, userAgent);
        if (browser is null || system is null)
        {
            return browser ?? system;
        }

        return $"{browser} · {system}";
    }

    private static string? Find((string Marker, string Name)[] names, string userAgent) =>
        names.FirstOrDefault(name => userAgent.Contains(name.Marker, StringComparison.Ordinal)).Name;
}
