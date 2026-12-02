namespace CampusCanteen.Domain.Accounts;

/// <summary>
/// A student's sign-up waiting for the code sent to its email (R24, D53; aggregate root). The account exists only once
/// the code is verified; until then this holds what the account will be made from. The password and the code are kept
/// only as hashes, made outside the domain (<see cref="IPasswordHasher"/>). One per email.
/// </summary>
public sealed class PendingRegistration
{
    private PendingRegistration(
        Guid id, string email, string name, string passwordHash, string codeHash, DateTime sentAtUtc, DateTime expiresAtUtc)
    {
        Id = id;
        Email = email;
        Name = name;
        PasswordHash = passwordHash;
        CodeHash = codeHash;
        SentAtUtc = sentAtUtc;
        ExpiresAtUtc = expiresAtUtc;
    }

    public Guid Id { get; }

    /// <summary>Trimmed and lower case, as an account's (R15).</summary>
    public string Email { get; }

    public string Name { get; private set; }

    public string PasswordHash { get; private set; }

    public string CodeHash { get; private set; }

    /// <summary>When the current code was sent (UTC); a new one may be sent <see cref="VerificationPolicy.ResendAfter"/> later.</summary>
    public DateTime SentAtUtc { get; private set; }

    /// <summary>When the current code stops working (UTC).</summary>
    public DateTime ExpiresAtUtc { get; private set; }

    /// <summary>Wrong codes typed since the current one was sent; at <see cref="VerificationPolicy.MaxAttempts"/> it is void.</summary>
    public int FailedAttempts { get; private set; }

    /// <summary>
    /// A new sign-up with a new, time-ordered id (D21). The email and the name are the ones <c>Account.CanCreate</c>
    /// accepted (the handler checks them first), so they are only normalised here.
    /// </summary>
    public static PendingRegistration Start(
        string email, string name, string passwordHash, string codeHash, DateTime nowUtc, VerificationPolicy policy)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);
        ArgumentException.ThrowIfNullOrWhiteSpace(codeHash);
        ArgumentNullException.ThrowIfNull(policy);
        EnsureUtc(nowUtc);

        return new PendingRegistration(
            Guid.CreateVersion7(), Account.NormalizeEmail(email), name.Trim(), passwordHash, codeHash, nowUtc, nowUtc + policy.CodeLifetime);
    }

    /// <summary>When a new code may be sent.</summary>
    public DateTime ResendAtUtc(VerificationPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(policy);
        return SentAtUtc + policy.ResendAfter;
    }

    /// <summary>R24: a new code only after the wait since the last one (<c>Account.CodeResendTooSoon</c>, 429).</summary>
    public Result CanRenew(DateTime nowUtc, VerificationPolicy policy)
    {
        EnsureUtc(nowUtc);
        var resendAt = ResendAtUtc(policy);
        return nowUtc < resendAt ? AccountErrors.CodeResendTooSoon(resendAt - nowUtc) : Result.Success();
    }

    /// <summary>
    /// A new code for the same email: the name and password asked with it replace the old ones, the old code is void and
    /// the attempts start again. Refused, changing nothing, while <see cref="CanRenew"/> refuses.
    /// </summary>
    public Result Renew(string name, string passwordHash, string codeHash, DateTime nowUtc, VerificationPolicy policy)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);
        ArgumentException.ThrowIfNullOrWhiteSpace(codeHash);

        var can = CanRenew(nowUtc, policy);
        if (can.IsFailure)
        {
            return can;
        }

        Name = name.Trim();
        PasswordHash = passwordHash;
        CodeHash = codeHash;
        SentAtUtc = nowUtc;
        ExpiresAtUtc = nowUtc + policy.CodeLifetime;
        FailedAttempts = 0;
        return Result.Success();
    }

    /// <summary>
    /// R24: whether the code typed verifies this sign-up, in this order: a code already void after too many wrong attempts
    /// (<c>Account.CodeAttemptsExceeded</c>), an expired one (<c>Account.CodeExpired</c>), a wrong one
    /// (<c>Account.CodeWrong</c>, counted; the attempt that reaches the limit answers <c>CodeAttemptsExceeded</c>).
    /// Whether the code matches its hash is checked outside (<paramref name="codeMatches"/>). A wrong code changes
    /// <see cref="FailedAttempts"/>, so the caller saves it even though the answer is a failure.
    /// </summary>
    public Result Verify(bool codeMatches, DateTime nowUtc, VerificationPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(policy);
        EnsureUtc(nowUtc);

        if (FailedAttempts >= policy.MaxAttempts)
        {
            return AccountErrors.CodeAttemptsExceeded;
        }

        if (nowUtc >= ExpiresAtUtc)
        {
            return AccountErrors.CodeExpired;
        }

        if (codeMatches)
        {
            return Result.Success();
        }

        FailedAttempts++;
        return FailedAttempts >= policy.MaxAttempts ? AccountErrors.CodeAttemptsExceeded : AccountErrors.CodeWrong;
    }

    /// <summary>The student account this sign-up becomes (D42: a student, no TOTP secret).</summary>
    public Result<Account> ToAccount() => Account.Create(Email, Name, PasswordHash, AccountRole.Student);

    /// <summary>A local instant compared with UTC ticks is a bug in the caller, not an expected failure (as <c>Order</c>).</summary>
    private static void EnsureUtc(DateTime value)
    {
        if (value.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException($"Must be a UTC instant (Kind is {value.Kind}).", nameof(value));
        }
    }
}
