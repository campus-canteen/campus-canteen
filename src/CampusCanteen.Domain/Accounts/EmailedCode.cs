namespace CampusCanteen.Domain.Accounts;

/// <summary>
/// The rules of a 6-digit code sent by email (R24, D53; R25, D58), shared by <see cref="PendingRegistration"/> and
/// <see cref="PendingPasswordReset"/>: when a new one may be sent, and whether one typed is accepted.
/// </summary>
internal static class EmailedCode
{
    /// <summary>R24: a new code only after the wait since the last one (<c>Account.CodeResendTooSoon</c>, 429).</summary>
    public static Result CanRenew(DateTime sentAtUtc, DateTime nowUtc, VerificationPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(policy);
        EnsureUtc(nowUtc);
        var resendAt = sentAtUtc + policy.ResendAfter;
        return nowUtc < resendAt ? AccountErrors.CodeResendTooSoon(resendAt - nowUtc) : Result.Success();
    }

    /// <summary>
    /// Whether a typed code is accepted, in this order: a code already void after too many wrong attempts
    /// (<c>Account.CodeAttemptsExceeded</c>), an expired one (<c>Account.CodeExpired</c>), a wrong one
    /// (<c>Account.CodeWrong</c>, counted in <paramref name="failedAttempts"/>; the attempt that reaches the limit answers
    /// <c>CodeAttemptsExceeded</c>).
    /// </summary>
    public static Result Verify(
        ref int failedAttempts, DateTime expiresAtUtc, bool codeMatches, DateTime nowUtc, VerificationPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(policy);
        EnsureUtc(nowUtc);

        if (failedAttempts >= policy.MaxAttempts)
        {
            return AccountErrors.CodeAttemptsExceeded;
        }

        if (nowUtc >= expiresAtUtc)
        {
            return AccountErrors.CodeExpired;
        }

        if (codeMatches)
        {
            return Result.Success();
        }

        failedAttempts++;
        return failedAttempts >= policy.MaxAttempts ? AccountErrors.CodeAttemptsExceeded : AccountErrors.CodeWrong;
    }

    /// <summary>A local instant compared with UTC ticks is a bug in the caller, not an expected failure (as <c>Order</c>).</summary>
    public static void EnsureUtc(DateTime value)
    {
        if (value.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException($"Must be a UTC instant (Kind is {value.Kind}).", nameof(value));
        }
    }
}
