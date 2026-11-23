using CampusCanteen.Domain.Accounts;

using Microsoft.AspNetCore.Identity;

namespace CampusCanteen.Api.Common.Auth;

/// <summary>
/// <see cref="IPasswordHasher"/> with ASP.NET Core Identity's hasher (D42): PBKDF2 with HMAC-SHA512, a random salt per
/// password and 100 000 iterations, all stored in the one hash string. Only the hasher is used, not Identity's stores.
/// </summary>
public sealed class IdentityPasswordHasher : IPasswordHasher
{
    private readonly PasswordHasher<IdentityPasswordHasher> _hasher = new();

    // Identity's hasher takes a "user" it never reads; this instance stands in for it.
    public string Hash(string password) => _hasher.HashPassword(this, password);

    public bool Verify(string hash, string password) =>
        _hasher.VerifyHashedPassword(this, hash, password) != PasswordVerificationResult.Failed;
}
