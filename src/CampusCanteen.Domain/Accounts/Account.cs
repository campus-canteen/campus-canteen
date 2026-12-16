using System.Security.Cryptography;

using CampusCanteen.Domain.MenuItems;
using CampusCanteen.Domain.Notifications;

namespace CampusCanteen.Domain.Accounts;

/// <summary>
/// Someone who signs in (D42), with one role (aggregate root). Only the password's hash is kept; hashing happens
/// outside the domain, behind <see cref="IPasswordHasher"/>. An administrator also has a TOTP secret, the second
/// factor of its sign-in (R17); canteen staff accounts can be deactivated and moved between the two staff roles (R18).
/// </summary>
public sealed class Account
{
    public const int MaxEmailLength = 254;
    public const int MaxNameLength = 100;
    public const int MinPasswordLength = 8;

    /// <summary>A long passphrase is welcome; the cap only stops a megabyte "password" from being hashed.</summary>
    public const int MaxPasswordLength = 128;

    /// <summary>
    /// 32 base32 characters = 160 bits, the secret length RFC 4226 recommends for HMAC-SHA1. Longer is accepted.
    /// </summary>
    public const int MinTotpSecretLength = 32;

    /// <summary>The languages the app and its emails speak (D57); an account stores one of them, lower case (D68).</summary>
    public static IReadOnlyList<string> Languages { get; } = ["en", "ro", "fr"];

    /// <summary>The longest stored language code, with room to spare.</summary>
    public const int MaxLanguageLength = 8;

    private const string Base32Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    // EF Core binds this constructor too and sets the other columns through their private setters (step F5: at most five
    // parameters; ModelMatchesMigrationsTests checks the model did not change).
    private Account(Guid id, string email, string name, string passwordHash, AccountRole role)
    {
        Id = id;
        Email = email;
        Name = name;
        PasswordHash = passwordHash;
        Role = role;
        SecurityStamp = NewSecurityStamp();
    }

    public Guid Id { get; }

    /// <summary>Trimmed and lower case, so one email is one account however it is typed (R15).</summary>
    public string Email { get; }

    public string Name { get; private set; }

    public string PasswordHash { get; private set; }

    /// <summary>
    /// A random value that changes whenever the password does (R26, D58). The sign-in cookie carries the one it was issued
    /// with, so a session whose stamp no longer matches ends at its next request.
    /// </summary>
    public string SecurityStamp { get; private set; }

    public AccountRole Role { get; private set; }

    /// <summary>A deactivated account cannot sign in, and its open sessions end at their next request (R18).</summary>
    public bool IsActive { get; private set; } = true;

    /// <summary>
    /// The administrator's TOTP secret in base32, upper case without padding (R17); <c>null</c> for every other role.
    /// It must be readable to check a code, so unlike the password it is not hashed.
    /// </summary>
    public string? TotpSecret { get; private set; }

    /// <summary>
    /// The language the person chose (D68): <c>en</c>, <c>ro</c> or <c>fr</c>, or <c>null</c> when none was chosen yet.
    /// Every email to the account is written in it; a request's language counts only while it is <c>null</c>.
    /// </summary>
    public string? PreferredLanguage { get; private set; }

    /// <summary>The allergens a student hides on the menu (D68), the same flags as a dish's (R22); always none for staff.</summary>
    public Allergens HiddenAllergens { get; private set; }

    /// <summary>The kinds of notification a student also wants by email (D70); none by default, always none for staff.</summary>
    public NotificationKind EmailNotifications { get; private set; }

    /// <summary>Whether the student wants this kind of notification by email (D70).</summary>
    public bool WantsEmail(NotificationKind kind) => kind != NotificationKind.None && EmailNotifications.HasFlag(kind);

    /// <summary>
    /// The language an email to this account is written in (D68): the stored one, else <paramref name="requested"/>
    /// (the page's), which <c>EmailText.Pick</c> then reads.
    /// </summary>
    public string? EmailLanguage(string? requested) => PreferredLanguage ?? requested;

    /// <summary>
    /// R36 (D68): what a person changes on their own profile. <c>null</c> keeps a value. The name has 1 to 100
    /// characters, trimmed; the language is one of <see cref="Languages"/>, any case; hidden allergens are from the list,
    /// and only a student has any (staff may send none); the kinds of notification by email likewise (D70). Checked in
    /// that order, all or nothing.
    /// </summary>
    public Result ChangeProfile(ProfileChange change)
    {
        ArgumentNullException.ThrowIfNull(change);

        var language = change.Language?.Trim().ToLowerInvariant();
        var valid = CheckProfile(change with { Language = language });
        if (valid.IsFailure)
        {
            return valid;
        }

        Name = change.Name?.Trim() ?? Name;
        PreferredLanguage = language ?? PreferredLanguage;
        HiddenAllergens = change.HiddenAllergens ?? HiddenAllergens;
        EmailNotifications = change.EmailNotifications ?? EmailNotifications;
        return Result.Success();
    }

    /// <summary>
    /// R18 widened by D68: the administrator deactivates or reactivates a student. Any other account is not a student
    /// and is refused as <c>Account.NotFound</c>, so staff stay under the staff routes.
    /// </summary>
    public Result SetStudentActive(bool isActive)
    {
        if (Role != AccountRole.Student)
        {
            return AccountErrors.NotFound(Id);
        }

        IsActive = isActive;
        return Result.Success();
    }

    /// <summary>Whether <paramref name="role"/> is canteen staff, the accounts the administrator manages (R18).</summary>
    public static bool IsStaffRole(AccountRole role) => role is AccountRole.Manager or AccountRole.CounterStaff;

    /// <summary>
    /// The staff role a request names, by its exact name and ignoring case (<c>"Manager"</c>, <c>"CounterStaff"</c>).
    /// A number, another role or nothing is <c>Account.RoleNotStaff</c> (R18).
    /// </summary>
    public static Result<AccountRole> ParseStaffRole(string? role)
    {
        foreach (var staffRole in (AccountRole[])[AccountRole.Manager, AccountRole.CounterStaff])
        {
            if (string.Equals(role?.Trim(), staffRole.ToString(), StringComparison.OrdinalIgnoreCase))
            {
                return staffRole;
            }
        }

        return AccountErrors.RoleNotStaff;
    }
    /// <summary>
    /// Checks what a person types when an account is made, before the password is hashed, so a malformed request is a
    /// 400 whatever is stored. Email first, then name, then password.
    /// </summary>
    public static Result CanCreate(string? email, string? name, string? password)
    {
        var details = CheckDetails(email, name);
        return details.IsFailure ? details : CheckPassword(password);
    }

    /// <summary>R15: a password has 8 to 128 characters. Checked before it is hashed, so a bad one is a 400 whatever is stored.</summary>
    public static Result CheckPassword(string? password)
    {
        var length = password?.Length ?? 0;
        if (length < MinPasswordLength)
        {
            return AccountErrors.PasswordTooShort;
        }

        return length > MaxPasswordLength ? AccountErrors.PasswordTooLong : Result.Success();
    }

    /// <summary>
    /// A new password (R25, R26, D58), already checked by <see cref="CheckPassword"/> and hashed outside the domain. The
    /// account gets a new <see cref="SecurityStamp"/>, so every session issued before ends at its next request.
    /// </summary>
    public void SetPassword(string passwordHash)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);
        PasswordHash = passwordHash;
        SecurityStamp = NewSecurityStamp();
    }

    /// <summary>
    /// The administrator gives a staff account a new password (D58), within R18's reach: any other account is refused as
    /// <c>Account.NotFound</c>, as <see cref="ChangeStaff"/> does.
    /// </summary>
    public Result ResetStaffPassword(string passwordHash)
    {
        if (!IsStaffRole(Role))
        {
            return AccountErrors.NotFound(Id);
        }

        SetPassword(passwordHash);
        return Result.Success();
    }

    /// <summary>
    /// Gives the account the TOTP secret its seed entry now holds (D69, F8: a development account follows the credentials
    /// generated on its machine). Checked as <see cref="Create"/> checks it (R17): an administrator needs a valid one, any
    /// other role none. A new secret also gives a new <see cref="SecurityStamp"/>, so sessions signed in with the old one
    /// end; the same secret changes nothing.
    /// </summary>
    public Result ReplaceTotpSecret(string? totpSecret)
    {
        var secret = totpSecret?.Trim().ToUpperInvariant();
        var check = CheckTotpSecret(Role, secret);
        if (check.IsFailure)
        {
            return check;
        }

        if (secret != TotpSecret)
        {
            TotpSecret = secret;
            SecurityStamp = NewSecurityStamp();
        }

        return Result.Success();
    }

    /// <summary>
    /// Creates an account with a new, time-ordered id (D21). Email uniqueness (R15) needs every account: the handler
    /// checks it. An administrator needs <paramref name="totpSecret"/> (R17), and no other role may have one; it is
    /// stored upper case.
    /// </summary>
    public static Result<Account> Create(
        string? email, string? name, string passwordHash, AccountRole role, string? totpSecret = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);

        var details = CheckDetails(email, name);
        if (details.IsFailure)
        {
            return details.Error;
        }

        var secret = totpSecret?.Trim().ToUpperInvariant();
        var secretCheck = CheckTotpSecret(role, secret);
        if (secretCheck.IsFailure)
        {
            return secretCheck.Error;
        }

        return new Account(Guid.CreateVersion7(), NormalizeEmail(email!), name!.Trim(), passwordHash, role) { TotpSecret = secret };
    }

    /// <summary>
    /// What the administrator may change on a staff account (R18): its role (a staff role only) and whether it is active.
    /// <c>null</c> keeps the current value. Any other account is not staff and is refused as <c>Account.NotFound</c>, so
    /// students and administrators cannot be reached through the staff routes. All or nothing.
    /// </summary>
    public Result ChangeStaff(AccountRole? role, bool? isActive)
    {
        if (!IsStaffRole(Role))
        {
            return AccountErrors.NotFound(Id);
        }

        if (role is { } newRole && !IsStaffRole(newRole))
        {
            return AccountErrors.RoleNotStaff;
        }

        Role = role ?? Role;
        IsActive = isActive ?? IsActive;
        return Result.Success();
    }

    /// <summary>
    /// R23 (D53): a student signs up only with an email whose domain, the part after the <c>@</c>, is one of
    /// <paramref name="allowedDomains"/>, ignoring case; a subdomain is another domain. The email is one
    /// <see cref="CanCreate"/> accepted. Sign-in and the staff accounts never ask this.
    /// </summary>
    public static Result CheckStudentDomain(string email, IReadOnlyCollection<string> allowedDomains)
    {
        ArgumentNullException.ThrowIfNull(email);
        ArgumentNullException.ThrowIfNull(allowedDomains);

        var domain = email.Trim()[(email.Trim().LastIndexOf('@') + 1)..];
        return allowedDomains.Any(allowed => string.Equals(domain, allowed.Trim(), StringComparison.OrdinalIgnoreCase))
            ? Result.Success()
            : AccountErrors.EmailDomainNotAllowed(allowedDomains);
    }

    /// <summary>How every email is stored and looked up: trimmed, lower case.</summary>
    public static string NormalizeEmail(string email)
    {
        ArgumentNullException.ThrowIfNull(email);
        return email.Trim().ToLowerInvariant();
    }

    /// <summary>128 random bits as 32 lower-case hex characters; not an id, so not a <c>Guid.CreateVersion7()</c>.</summary>
    private static string NewSecurityStamp() => Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));

    /// <summary>R17: an administrator has a base32 secret of at least 160 bits; no other role has one.</summary>
    private static Result CheckTotpSecret(AccountRole role, string? secret)
    {
        if (role != AccountRole.Administrator)
        {
            return secret is null ? Result.Success() : AccountErrors.TotpSecretNotAllowed;
        }

        return secret is { Length: >= MinTotpSecretLength } && secret.All(c => Base32Alphabet.Contains(c, StringComparison.Ordinal))
            ? Result.Success()
            : AccountErrors.TotpSecretInvalid;
    }

    /// <summary>
    /// R15: an email is given and has an email's shape (<c>Account.EmailRequired</c>, <c>Account.EmailInvalid</c>, 400).
    /// Part of <see cref="CanCreate"/>; the password reset (R25) checks only this before it looks anything up.
    /// </summary>
    public static Result CheckEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return AccountErrors.EmailRequired;
        }

        return IsEmail(email.Trim()) ? Result.Success() : AccountErrors.EmailInvalid;
    }

    /// <summary>The profile's checks (R36), on the language already trimmed and lower case; <c>null</c> is kept, so passes.</summary>
    private Result CheckProfile(ProfileChange change)
    {
        var validName = change.Name is null ? Result.Success() : CheckName(change.Name);
        if (validName.IsFailure)
        {
            return validName;
        }

        if (change.Language is not null && !Languages.Contains(change.Language))
        {
            return AccountErrors.LanguageInvalid;
        }

        var validAllergens = change.HiddenAllergens is { } hidden ? CheckHiddenAllergens(hidden) : Result.Success();
        if (validAllergens.IsFailure)
        {
            return validAllergens;
        }

        return change.EmailNotifications is { } kinds ? CheckEmailNotifications(kinds) : Result.Success();
    }

    private Result CheckEmailNotifications(NotificationKind kinds)
    {
        if (!NotificationKindList.IsFromList(kinds))
        {
            return AccountErrors.EmailNotificationsInvalid;
        }

        return kinds != NotificationKind.None && Role != AccountRole.Student
            ? AccountErrors.EmailNotificationsStudentsOnly
            : Result.Success();
    }

    private Result CheckHiddenAllergens(Allergens hidden)
    {
        if (!AllergenList.IsFromList(hidden))
        {
            return AccountErrors.AllergensInvalid;
        }

        return hidden != Allergens.None && Role != AccountRole.Student ? AccountErrors.AllergensStudentsOnly : Result.Success();
    }

    private static Result CheckName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return AccountErrors.NameRequired;
        }

        return name.Trim().Length > MaxNameLength ? AccountErrors.NameTooLong : Result.Success();
    }

    private static Result CheckDetails(string? email, string? name)
    {
        var valid = CheckEmail(email);
        if (valid.IsFailure)
        {
            return valid;
        }

        return CheckName(name);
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
