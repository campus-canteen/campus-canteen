namespace CampusCanteen.Domain.Accounts;

/// <summary>
/// Store of the sign-ups waiting for their code (R24, D53). Same contract as every repository (D13): expected failures
/// with exactly these codes, never <c>null</c> or an exception. Emails are looked up through
/// <see cref="Account.NormalizeEmail"/>. Each pending registration has a <c>Version</c> token, so two requests that read
/// the same one cannot both save a change: the second is a <c>Concurrency.Conflict</c> (409) when the unit of work saves.
/// </summary>
public interface IPendingRegistrationRepository
{
    /// <summary>The sign-up waiting at <paramref name="email"/>, tracked. Fails with <c>Account.RegistrationNotFound</c> (404).</summary>
    Task<Result<PendingRegistration>> GetByEmailAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a new one. A racing request that added one for the same email first is a <c>Concurrency.Conflict</c> (409)
    /// when the unit of work saves (the unique email index).
    /// </summary>
    Task<Result<PendingRegistration>> AddAsync(PendingRegistration registration, CancellationToken cancellationToken = default);

    /// <summary>Marks a changed one to be saved. Fails with <c>Account.RegistrationNotFound</c> (404) when it no longer exists.</summary>
    Task<Result<PendingRegistration>> UpdateAsync(PendingRegistration registration, CancellationToken cancellationToken = default);

    /// <summary>Removes one (verified, or its email taken). Fails with <c>Account.RegistrationNotFound</c> (404) when it no longer exists.</summary>
    Task<Result> RemoveAsync(PendingRegistration registration, CancellationToken cancellationToken = default);
}
