using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.Features.Accounts.SeedAccounts;

/// <summary>
/// The <c>Accounts</c> section: accounts made at startup when missing (D42: every role but the student is seeded).
/// Only <c>appsettings.Development.json</c> has any, all SYNTHETIC: their emails, names and roles. Their passwords and
/// the administrator's TOTP secret are in no tracked file (D69, F8): each machine generates them once into
/// <c>.dev-accounts.json</c> at the repository root (gitignored), which <see cref="DevAccountsFile"/> adds in Development,
/// and CI generates new ones for every run. No other environment seeds one.
/// </summary>
public sealed class AccountSeedOptions
{
    public const string SectionName = "Accounts";

    public IReadOnlyList<SeedAccount> Seed { get; init; } = [];
}

public sealed class SeedAccount
{
    public string? Email { get; init; }

    public string? Name { get; init; }

    public string? Password { get; init; }

    public AccountRole Role { get; init; }

    /// <summary>The administrator's TOTP secret in base32 (R17); only an administrator has one.</summary>
    public string? TotpSecret { get; init; }
}
