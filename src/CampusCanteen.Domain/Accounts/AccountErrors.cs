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

    /// <summary>
    /// R30 (D62): too many wrong sign-ins for this email or from this address; every sign-in waits until
    /// <paramref name="wait"/> has passed, the right password too.
    /// </summary>
    public static Error TooManySignIns(TimeSpan wait)
    {
        var minutes = Math.Max(1, (int)Math.Ceiling(wait.TotalMinutes));
        return Error.TooManyRequests("Account.TooManySignIns", $"Too many wrong sign-ins. Try again in {minutes} min.") with
        {
            RetryAfter = wait,
        };
    }

    public static Error RoleNotStaff => Error.Validation("Account.RoleNotStaff", "Role must be Manager or CounterStaff.");

    public static Error TotpSecretInvalid => Error.Validation("Account.TotpSecretInvalid", $"An administrator needs a TOTP secret of at least {Account.MinTotpSecretLength} base32 characters (A-Z, 2-7).");

    /// <summary>R23: only the university's addresses sign up as students (D53).</summary>
    public static Error EmailDomainNotAllowed(IEnumerable<string> domains) => Error.Validation(
        "Account.EmailDomainNotAllowed",
        $"Students sign up with a university email ending in {string.Join(" or ", domains.Select(d => "@" + d))}.");

    /// <summary>R24: no sign-up is waiting for a code at this email (none asked for, or already verified).</summary>
    public static Error RegistrationNotFound => Error.NotFound(
        "Account.RegistrationNotFound", "No sign-up is waiting for a code at this email. Ask for a code first.");

    /// <summary>R24: a new code only after the wait since the last one.</summary>
    public static Error CodeResendTooSoon(TimeSpan wait) => Error.TooManyRequests(
        "Account.CodeResendTooSoon",
        $"A code was sent a moment ago. Ask for a new one in {Math.Max(1, (int)Math.Ceiling(wait.TotalSeconds))} s.");

    public static Error CodeExpired => Error.BusinessRule(
        "Account.CodeExpired", "This code has expired. Ask for a new one.");

    public static Error CodeWrong => Error.BusinessRule(
        "Account.CodeWrong", "The code is wrong. Check the email and type it again.");

    public static Error CodeAttemptsExceeded => Error.BusinessRule(
        "Account.CodeAttemptsExceeded", "Too many wrong codes. Ask for a new one.");

    /// <summary>R26: changing one's own password starts with the current one, and it was wrong.</summary>
    public static Error CurrentPasswordWrong => Error.BusinessRule(
        "Account.CurrentPasswordWrong", "The current password is wrong.");

    /// <summary>R36 (D68): a profile's language is one the app speaks.</summary>
    public static Error LanguageInvalid => Error.Validation(
        "Account.LanguageInvalid", $"Language must be one of {string.Join(", ", Account.Languages)}.");

    /// <summary>R36 (D68): only a student hides allergens on the menu.</summary>
    public static Error AllergensStudentsOnly => Error.Validation(
        "Account.AllergensStudentsOnly", "Only a student hides allergens.");

    /// <summary>R36: hidden allergens are flags of the list (R22); any other bit is refused.</summary>
    public static Error AllergensInvalid => Error.Validation(
        "Account.AllergensInvalid", "Hidden allergens must be from the list of 14.");

    /// <summary>D70: only a student is notified, so only a student chooses notifications by email.</summary>
    public static Error EmailNotificationsStudentsOnly => Error.Validation(
        "Account.EmailNotificationsStudentsOnly", "Only a student chooses notifications by email.");

    /// <summary>D70: the email choices are kinds of notification; any other bit is refused.</summary>
    public static Error EmailNotificationsInvalid => Error.Validation(
        "Account.EmailNotificationsInvalid", "Email notifications must be kinds of notification.");

    /// <summary>D68: the administrator's student list starts at page 1.</summary>
    public static Error InvalidPage => Error.Validation("Account.InvalidPage", "Page must be 1 or more.");

    /// <summary>R18 (D68): deactivating or reactivating a student says which.</summary>
    public static Error IsActiveRequired => Error.Validation("Account.IsActiveRequired", "isActive is required: true or false.");

    /// <summary>R37 (D68): an order still to collect keeps the account; cancel it first.</summary>
    public static Error HasOrderToCollect => Error.Conflict(
        "Account.HasOrderToCollect", "You have an order still to collect. Cancel it before deleting your account.");

    /// <summary>R37 (D68): money left in the wallet keeps the account; the counter pays it out first (R34).</summary>
    public static Error WalletNotEmpty => Error.Conflict(
        "Account.WalletNotEmpty", "Your wallet still holds money. Ask the counter to pay it out before deleting your account.");

    public static Error TotpSecretNotAllowed => Error.Validation("Account.TotpSecretNotAllowed", "Only an administrator has a TOTP secret.");
}
