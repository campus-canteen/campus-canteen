using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>A readable stand-in for the real hasher: <c>"hashed:" + password</c>. It counts hashes, so a test can prove a refused password was never hashed.</summary>
public sealed class FakePasswordHasher : IPasswordHasher
{
    public const string Prefix = "hashed:";

    public int HashCount { get; private set; }

    public string Hash(string password)
    {
        HashCount++;
        return Prefix + password;
    }

    public bool Verify(string hash, string password) => hash == Prefix + password;
}
