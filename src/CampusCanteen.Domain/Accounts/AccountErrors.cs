namespace CampusCanteen.Domain.Accounts;

public static class AccountErrors
{
    public static Error EmailRequired => Error.Validation("Account.EmailRequired", "Email is required.");

    public static Error EmailInvalid => Error.Validation("Account.EmailInvalid", "Email is not a valid email address.");

    public static Error NameRequired => Error.Validation("Account.NameRequired", "Name is required.");

    public static Error NameTooLong => Error.Validation("Account.NameTooLong", $"Name can have at most {Account.MaxNameLength} characters.");

    public static Error PasswordTooShort => Error.Validation("Account.PasswordTooShort", $"Password must have at least {Account.MinPasswordLength} characters.");

    public static Error PasswordTooLong => Error.Validation("Account.PasswordTooLong", $"Password can have at most {Account.MaxPasswordLength} characters.");

    public static Error EmailTaken => Error.Conflict("Account.EmailTaken", "An account with this email already exists.");

    public static Error DuplicateId(Guid id) => Error.Conflict("Account.DuplicateId", $"Account '{id}' already exists.");

    public static Error NotFound(Guid id) => Error.NotFound("Account.NotFound", $"Account '{id}' was not found.");

    public static Error EmailNotFound => Error.NotFound("Account.NotFound", "No account has this email.");

    /// <summary>One message for an unknown email and a wrong password, so sign-in never says which one it was.</summary>
    public static Error InvalidCredentials => Error.Unauthorized("Account.InvalidCredentials", "The email or the password is wrong.");

    /// <summary>The administrator's second factor (R17): the 6-digit code was missing or wrong, the password was right.</summary>
    public static Error CodeRequired => Error.Unauthorized("Account.CodeRequired", "Administrators also give the 6-digit code from their authenticator app; it was missing or wrong.");

    public static Error RoleNotStaff => Error.Validation("Account.RoleNotStaff", "Role must be Manager or CounterStaff.");

    public static Error TotpSecretInvalid => Error.Validation("Account.TotpSecretInvalid", $"An administrator needs a TOTP secret of at least {Account.MinTotpSecretLength} base32 characters (A-Z, 2-7).");

    public static Error TotpSecretNotAllowed => Error.Validation("Account.TotpSecretNotAllowed", "Only an administrator has a TOTP secret.");
}
