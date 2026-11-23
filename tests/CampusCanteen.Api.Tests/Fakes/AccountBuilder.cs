using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>Accounts for handler tests, hashed the way <see cref="FakePasswordHasher"/> checks them.</summary>
public static class AccountBuilder
{
    public const string Password = "correct-horse";

    public static Account With(string email, AccountRole role = AccountRole.Student, string password = Password) =>
        Account.Create(email, "Ana Pop", FakePasswordHasher.Prefix + password, role).Value;
}
