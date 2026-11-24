using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.Features.Accounts.SeedAccounts;

/// <summary>
/// The <c>Accounts</c> section: accounts made at startup when missing (D42: every role but the student is seeded).
/// Only <c>appsettings.Development.json</c> has any, all SYNTHETIC with development passwords; no other environment
/// seeds one.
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
