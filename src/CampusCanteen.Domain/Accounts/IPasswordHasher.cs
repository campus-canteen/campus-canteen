namespace CampusCanteen.Domain.Accounts;

/// <summary>
/// Hashes and checks passwords (D42). The domain stores only the hash; the API implements this with ASP.NET Core
/// Identity's password hasher, and the unit tests with a readable fake.
/// </summary>
public interface IPasswordHasher
{
    /// <summary>A salted hash of <paramref name="password"/>; hashing the same password twice gives two different hashes.</summary>
    string Hash(string password);

    /// <summary>Whether <paramref name="password"/> is the one <paramref name="hash"/> was made from.</summary>
    bool Verify(string hash, string password);
}
