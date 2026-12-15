using System.Security.Cryptography;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Seed;

/// <summary>One development account: SYNTHETIC, with its generated password and, for the administrator, TOTP secret.</summary>
internal sealed record DevAccount(string Email, string Name, AccountRole Role, string Password, string? TotpSecret);

/// <summary>
/// The development credentials (D69, F8, teacher's review MIN-08): the three SYNTHETIC staff accounts the API seeds in
/// Development, each with a random password and the administrator with a random TOTP secret, made on each machine and
/// in each CI run, never in a tracked file. <c>--dev-accounts</c> writes them to <c>.dev-accounts.json</c> (the API's
/// <c>Accounts:Seed</c>, which the e2e tests read too) and <c>.dev-accounts.postman_globals.json</c> (Newman's
/// <c>-g</c>), both gitignored, at the repository root.
/// </summary>
internal static class DevAccounts
{
    public const string SettingsFile = ".dev-accounts.json";
    public const string PostmanFile = ".dev-accounts.postman_globals.json";

    /// <summary>20 characters, letters and digits without the ones read alike (0 O 1 l I): about 116 bits, R15's 8 to 128.</summary>
    public const int PasswordLength = 20;

    private const string PasswordAlphabet = "abcdefghijkmnopqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>New credentials for the three accounts: manager, counter staff, administrator.</summary>
    public static IReadOnlyList<DevAccount> Generate() =>
    [
        new("manager@canteen.example", "Canteen Manager (SYNTHETIC)", AccountRole.Manager, Password(), null),
        new("counter@canteen.example", "Counter Staff (SYNTHETIC)", AccountRole.CounterStaff, Password(), null),
        // 32 base32 characters are 160 random bits, RFC 6238's SHA-1 key length, and R17's minimum.
        new("admin@canteen.example", "Administrator (SYNTHETIC)", AccountRole.Administrator, Password(),
            RandomNumberGenerator.GetString(Base32Alphabet, Account.MinTotpSecretLength)),
    ];

    /// <summary>The API's settings file: <c>Accounts:Seed</c> with every account, as the API binds it.</summary>
    public static string SettingsJson(IReadOnlyList<DevAccount> accounts)
    {
        var seed = new JsonArray([.. accounts.Select(account =>
        {
            var entry = new JsonObject
            {
                ["Email"] = account.Email,
                ["Name"] = account.Name,
                ["Role"] = account.Role.ToString(),
                ["Password"] = account.Password,
            };
            if (account.TotpSecret is not null)
            {
                entry["TotpSecret"] = account.TotpSecret;
            }

            return (JsonNode)entry;
        })]);
        var root = new JsonObject
        {
            ["_comment"] = "SYNTHETIC development credentials, made on this machine by `dotnet run --project tools/CampusCanteen.Seed -- --dev-accounts` (D69). Gitignored: never commit them, never reuse them anywhere real.",
            ["Accounts"] = new JsonObject { ["Seed"] = seed },
        };
        return root.ToJsonString(Indented);
    }

    /// <summary>Newman's globals (<c>-g</c>): the collections' <c>managerPassword</c>, <c>counterPassword</c>, <c>adminPassword</c>, <c>adminTotpSecret</c>.</summary>
    public static string PostmanGlobalsJson(IReadOnlyList<DevAccount> accounts)
    {
        var manager = accounts.Single(account => account.Role == AccountRole.Manager);
        var counter = accounts.Single(account => account.Role == AccountRole.CounterStaff);
        var admin = accounts.Single(account => account.Role == AccountRole.Administrator);
        var values = new JsonArray(
            Variable("managerPassword", manager.Password),
            Variable("counterPassword", counter.Password),
            Variable("adminPassword", admin.Password),
            Variable("adminTotpSecret", admin.TotpSecret!));
        var root = new JsonObject
        {
            ["id"] = "5c1f4b0e-8d2a-4c57-9a43-6d0eacc0f8a1",
            ["name"] = "CampusCanteen development accounts (SYNTHETIC, this machine)",
            ["_postman_variable_scope"] = "globals",
            ["values"] = values,
        };
        return root.ToJsonString(Indented);
    }

    /// <summary>
    /// Writes both files into <paramref name="folder"/>. An existing settings file is kept unless <paramref name="force"/>
    /// (a new one would sign every running session out and change the authenticator's secret): <c>false</c> then.
    /// </summary>
    public static bool Write(string folder, bool force, IReadOnlyList<DevAccount> accounts)
    {
        var settings = Path.Combine(folder, SettingsFile);
        if (File.Exists(settings) && !force)
        {
            return false;
        }

        File.WriteAllText(settings, SettingsJson(accounts) + Environment.NewLine);
        File.WriteAllText(Path.Combine(folder, PostmanFile), PostmanGlobalsJson(accounts) + Environment.NewLine);
        return true;
    }

    private static string Password() => RandomNumberGenerator.GetString(PasswordAlphabet, PasswordLength);

    private static JsonObject Variable(string key, string value) =>
        new() { ["key"] = key, ["value"] = value, ["type"] = "default", ["enabled"] = true };
}

/// <summary>
/// <c>--dev-accounts [--force] [--out folder]</c>: writes this machine's development credentials (D69, F8). The folder is
/// the current one by default, so the command runs from the repository root as the API expects (README §17).
/// </summary>
internal sealed record DevAccountsOptions(string Folder, bool Force)
{
    public const string Flag = "--dev-accounts";

    public const string Usage =
        "Usage: dotnet run --project tools/CampusCanteen.Seed -- --dev-accounts [--force] [--out folder (the current one)]";

    /// <summary>The options when <paramref name="args"/> start with <see cref="Flag"/>; <c>null</c> when they are not valid.</summary>
    public static DevAccountsOptions? Parse(IReadOnlyList<string> args)
    {
        if (args.Count == 0 || args[0] != Flag)
        {
            return null;
        }

        var folder = ".";
        var force = false;
        for (var i = 1; i < args.Count; i++)
        {
            if (args[i] == "--force")
            {
                force = true;
            }
            else if (args[i] == "--out" && i + 1 < args.Count)
            {
                folder = args[++i];
            }
            else
            {
                return null;
            }
        }

        return new DevAccountsOptions(folder, force);
    }
}

/// <summary>The <c>--dev-accounts</c> command: writes the files and says where they are, never a value (CI masks them).</summary>
internal static class DevAccountsCommand
{
    public static int Run(DevAccountsOptions? options)
    {
        if (options is null)
        {
            Console.Error.WriteLine(DevAccountsOptions.Usage);
            return 1;
        }

        var folder = Path.GetFullPath(options.Folder);
        var accounts = DevAccounts.Generate();
        if (!DevAccounts.Write(folder, options.Force, accounts))
        {
            Console.Error.WriteLine($"{Path.Combine(folder, DevAccounts.SettingsFile)} already exists: keeping it. Pass --force to make new credentials (every session ends, and the administrator's authenticator needs the new secret).");
            return 2;
        }

        // In GitHub Actions the values are masked in every later log line of the run.
        if (Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true")
        {
            foreach (var secret in accounts.SelectMany(account => new[] { account.Password, account.TotpSecret }).OfType<string>())
            {
                Console.WriteLine($"::add-mask::{secret}");
            }
        }

        Console.WriteLine($"""
            SYNTHETIC development credentials written (never commit them; both files are gitignored):
              {Path.Combine(folder, DevAccounts.SettingsFile)}  the API's Accounts:Seed in Development, read by the e2e tests too
              {Path.Combine(folder, DevAccounts.PostmanFile)}  Newman's globals: newman run ... -g {DevAccounts.PostmanFile}
            Accounts: {string.Join(", ", accounts.Select(account => account.Email))}. Their passwords are in the first file.
            The administrator's second factor: add its TotpSecret to an authenticator app (a key entered by hand, time-based, 6 digits).
            A running API reads the file when it starts: restart it, and existing accounts take the new values (D69).
            """);
        return 0;
    }
}
