using Microsoft.Extensions.Configuration.Json;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.FileProviders.Physical;

namespace CampusCanteen.Api.Features.Accounts.SeedAccounts;

/// <summary>
/// The development credentials (D69, F8, teacher's review MIN-08): in Development the seeded staff accounts, with their
/// passwords and the administrator's TOTP secret, come from <c>.dev-accounts.json</c> at the repository root, generated
/// once per machine (and per CI run) by the Seed tool and gitignored, never from a tracked file. <c>DevAccounts:File</c>
/// moves it (relative to the API's folder); empty, no file is read (the integration tests seed their own accounts).
/// </summary>
public static class DevAccountsFile
{
    public const string SettingKey = "DevAccounts:File";

    /// <summary>The repository root seen from <c>src/CampusCanteen.Api</c>, as <c>Email:PickupDirectory</c>'s <c>.mail</c>.</summary>
    public const string DefaultPath = "../../.dev-accounts.json";

    /// <summary>
    /// In Development, adds the file just above <c>appsettings.Development.json</c> (environment variables and the command
    /// line still win). A missing file stops the start with the one command that makes it, instead of a 401 later.
    /// </summary>
    public static void AddDevAccountsFile(this ConfigurationManager configuration, IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(environment);
        var setting = configuration.GetValue(SettingKey, DefaultPath)!;
        if (!environment.IsDevelopment() || setting.Length == 0)
        {
            return;
        }

        var path = Path.GetFullPath(setting, environment.ContentRootPath);
        if (!File.Exists(path))
        {
            throw new InvalidOperationException(
                $"No development credentials: {path} does not exist. From the repository root, run once: " +
                $"{SeedAccountsStartup.MissingCredentialsCommand} (README §17).");
        }

        // Just after appsettings.Development.json (at the bottom should it ever be missing).
        var environmentFile = $"appsettings.{environment.EnvironmentName}.json";
        var at = configuration.Sources.ToList().FindLastIndex(source => source is JsonConfigurationSource json && json.Path == environmentFile);
        // Its own file provider, without the default filter that hides a file whose name starts with a dot.
        configuration.Add<JsonConfigurationSource>(source =>
        {
            source.FileProvider = new PhysicalFileProvider(Path.GetDirectoryName(path)!, ExclusionFilters.None);
            source.Path = Path.GetFileName(path);
            source.Optional = false;
            source.ReloadOnChange = false;
        });
        var added = configuration.Sources[^1];
        configuration.Sources.RemoveAt(configuration.Sources.Count - 1);
        configuration.Sources.Insert(at + 1, added);
    }
}
