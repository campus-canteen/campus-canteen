namespace CampusCanteen.Domain.Accounts;

/// <summary>
/// A student's password reset waiting for the code sent to its email (R25, D58; aggregate root). The code follows R24's
/// rules (<see cref="VerificationPolicy"/>): it lasts a while, a new one is sent only after a wait, and too many wrong
/// codes void it. The code is kept only as a hash, made outside the domain (<see cref="IPasswordHasher"/>). One per
/// account; a new code replaces the old one.
/// </summary>
public sealed class PendingPasswordReset
{
    private PendingPasswordReset(Guid id, Guid accountId, string codeHash, DateTime sentAtUtc, DateTime expiresAtUtc)
    {
        Id = id;
        AccountId = accountId;
        CodeHash = codeHash;
        SentAtUtc = sentAtUtc;
        ExpiresAtUtc = expiresAtUtc;
    }

    public Guid Id { get; }

    /// <summary>The student whose password the code resets.</summary>
    public Guid AccountId { get; }

    public string CodeHash { get; private set; }

    /// <summary>When the current code was sent (UTC); a new one may be sent <see cref="VerificationPolicy.ResendAfter"/> later.</summary>
    public DateTime SentAtUtc { get; private set; }

    /// <summary>When the current code stops working (UTC).</summary>
    public DateTime ExpiresAtUtc { get; private set; }

    /// <summary>Wrong codes typed since the current one was sent; at <see cref="VerificationPolicy.MaxAttempts"/> it is void.</summary>
    public int FailedAttempts { get; private set; }

    /// <summary>A new reset with a new, time-ordered id (D21), for an account the handler found.</summary>
    public static PendingPasswordReset Start(Guid accountId, string codeHash, DateTime nowUtc, VerificationPolicy policy)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(codeHash);
        ArgumentNullException.ThrowIfNull(policy);
        EmailedCode.EnsureUtc(nowUtc);
        if (accountId == Guid.Empty)
        {
            throw new ArgumentException("A reset belongs to an account.", nameof(accountId));
        }

        return new PendingPasswordReset(Guid.CreateVersion7(), accountId, codeHash, nowUtc, nowUtc + policy.CodeLifetime);
    }

    /// <summary>R25 by R24's rule: a new code only after the wait since the last one (<c>Account.CodeResendTooSoon</c>).</summary>
    public Result CanRenew(DateTime nowUtc, VerificationPolicy policy) => EmailedCode.CanRenew(SentAtUtc, nowUtc, policy);

    /// <summary>A new code: the old one is void and the attempts start again. Refused, changing nothing, while <see cref="CanRenew"/> refuses.</summary>
    public Result Renew(string codeHash, DateTime nowUtc, VerificationPolicy policy)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(codeHash);

        var can = CanRenew(nowUtc, policy);
        if (can.IsFailure)
        {
            return can;
        }

        CodeHash = codeHash;
        SentAtUtc = nowUtc;
        ExpiresAtUtc = nowUtc + policy.CodeLifetime;
        FailedAttempts = 0;
        return Result.Success();
    }

    /// <summary>
    /// R25 by R24's rule: whether the code typed allows the reset, in this order: void after too many wrong attempts
    /// (<c>Account.CodeAttemptsExceeded</c>), expired (<c>Account.CodeExpired</c>), wrong (<c>Account.CodeWrong</c>,
    /// counted; the attempt that reaches the limit answers <c>CodeAttemptsExceeded</c>). Whether the code matches its hash
    /// is checked outside (<paramref name="codeMatches"/>). A wrong code changes <see cref="FailedAttempts"/>, so the
    /// caller saves it even though the answer is a failure.
    /// </summary>
    public Result Verify(bool codeMatches, DateTime nowUtc, VerificationPolicy policy)
    {
        var attempts = FailedAttempts;
        var verified = EmailedCode.Verify(ref attempts, ExpiresAtUtc, codeMatches, nowUtc, policy);
        FailedAttempts = attempts;
        return verified;
    }
}
