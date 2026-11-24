using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>Accounts for handler tests, hashed the way <see cref="FakePasswordHasher"/> checks them.</summary>
public static class AccountBuilder
{
    public const string Password = "correct-horse";

    /// <summary>Every administrator's TOTP secret (R17): the RFC 6238 SHA-1 test key, "12345678901234567890" in base32.</summary>
    public const string TotpSecret = "GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ";

    public static Account With(string email, AccountRole role = AccountRole.Student, string password = Password) =>
        Account.Create(
            email, "Ana Pop", FakePasswordHasher.Prefix + password, role, role == AccountRole.Administrator ? TotpSecret : null).Value;

    /// <summary>A staff account the administrator has deactivated (R18).</summary>
    public static Account Deactivated(string email, AccountRole role = AccountRole.Manager)
    {
        var account = With(email, role);
        account.ChangeStaff(null, isActive: false);
        return account;
    }
}
