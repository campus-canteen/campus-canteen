namespace CampusCanteen.Domain.Accounts;

/// <summary>
/// Someone who signs in (D42), with one role (aggregate root). Only the password's hash is kept; hashing happens
/// outside the domain, behind <see cref="IPasswordHasher"/>.
/// </summary>
public sealed class Account
{
    public const int MaxEmailLength = 254;
    public const int MaxNameLength = 100;
    public const int MinPasswordLength = 8;

    /// <summary>A long passphrase is welcome; the cap only stops a megabyte "password" from being hashed.</summary>
    public const int MaxPasswordLength = 128;

    private Account(Guid id, string email, string name, string passwordHash, AccountRole role)
    {
        Id = id;
        Email = email;
        Name = name;
        PasswordHash = passwordHash;
        Role = role;
    }

    public Guid Id { get; }

    /// <summary>Trimmed and lower case, so one email is one account however it is typed (R15).</summary>
    public string Email { get; }

    public string Name { get; }

    public string PasswordHash { get; }

    public AccountRole Role { get; }

    /// <summary>
    /// Checks what a person types when an account is made, before the password is hashed, so a malformed request is a
    /// 400 whatever is stored. Email first, then name, then password.
    /// </summary>
    public static Result CanCreate(string? email, string? name, string? password)
    {
        var details = CheckDetails(email, name);
        if (details.IsFailure)
        {
            return details;
        }

        var length = password?.Length ?? 0;
        if (length < MinPasswordLength)
        {
            return AccountErrors.PasswordTooShort;
        }

        return length > MaxPasswordLength ? AccountErrors.PasswordTooLong : Result.Success();
    }

    /// <summary>Creates an account with a new, time-ordered id (D21). Email uniqueness (R15) needs every account: the handler checks it.</summary>
    public static Result<Account> Create(string? email, string? name, string passwordHash, AccountRole role)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);

        var details = CheckDetails(email, name);
        if (details.IsFailure)
        {
            return details.Error;
        }

        return new Account(Guid.CreateVersion7(), NormalizeEmail(email!), name!.Trim(), passwordHash, role);
    }

    /// <summary>How every email is stored and looked up: trimmed, lower case.</summary>
    public static string NormalizeEmail(string email)
    {
        ArgumentNullException.ThrowIfNull(email);
        return email.Trim().ToLowerInvariant();
    }

    private static Result CheckDetails(string? email, string? name)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return AccountErrors.EmailRequired;
        }

        if (!IsEmail(email.Trim()))
        {
            return AccountErrors.EmailInvalid;
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            return AccountErrors.NameRequired;
        }

        return name.Trim().Length > MaxNameLength ? AccountErrors.NameTooLong : Result.Success();
    }

    /// <summary>
    /// A deliberately plain check: one <c>@</c>, something before it, a dotted domain after it, no spaces. Whether the
    /// mailbox exists is not something the canteen can know.
    /// </summary>
    private static bool IsEmail(string email)
    {
        var at = email.IndexOf('@', StringComparison.Ordinal);
        if (email.Length > MaxEmailLength || at <= 0 || at != email.LastIndexOf('@') || email.Any(char.IsWhiteSpace))
        {
            return false;
        }

        var domain = email[(at + 1)..];
        return domain.Contains('.', StringComparison.Ordinal) && !domain.StartsWith('.') && !domain.EndsWith('.');
    }
}
