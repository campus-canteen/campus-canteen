using CampusCanteen.Domain.Accounts;

namespace CampusCanteen.Api.Tests.Fakes;

/// <summary>
/// In-memory <see cref="IPendingRegistrationRepository"/> that honours the interface's error contract (R24). A test can
/// make the next add, update or remove fail, to reach the handler branches a real store only hits in a race.
/// </summary>
public sealed class FakePendingRegistrationRepository(params PendingRegistration[] registrations) : IPendingRegistrationRepository
{
    private readonly List<PendingRegistration> _registrations = [.. registrations];

    public IReadOnlyList<PendingRegistration> Registrations => _registrations;

    public Error? NextAddError { get; set; }

    public Error? NextUpdateError { get; set; }

    public Error? NextRemoveError { get; set; }

    public int UpdateCount { get; private set; }

    public Task<Result<PendingRegistration>> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var registration = _registrations.Find(r => r.Email == Account.NormalizeEmail(email));
        return Task.FromResult(registration is null
            ? AccountErrors.RegistrationNotFound
            : Result<PendingRegistration>.Success(registration));
    }

    public Task<Result<PendingRegistration>> AddAsync(PendingRegistration registration, CancellationToken cancellationToken = default)
    {
        if (Take(() => NextAddError, () => NextAddError = null) is { } error)
        {
            return Task.FromResult<Result<PendingRegistration>>(error);
        }

        _registrations.Add(registration);
        return Task.FromResult<Result<PendingRegistration>>(registration);
    }

    public Task<Result<PendingRegistration>> UpdateAsync(PendingRegistration registration, CancellationToken cancellationToken = default)
    {
        if (Take(() => NextUpdateError, () => NextUpdateError = null) is { } error)
        {
            return Task.FromResult<Result<PendingRegistration>>(error);
        }

        UpdateCount++;
        return Task.FromResult(_registrations.Contains(registration)
            ? Result<PendingRegistration>.Success(registration)
            : AccountErrors.RegistrationNotFound);
    }

    public Task<Result> RemoveAsync(PendingRegistration registration, CancellationToken cancellationToken = default)
    {
        if (Take(() => NextRemoveError, () => NextRemoveError = null) is { } error)
        {
            return Task.FromResult<Result>(error);
        }

        return Task.FromResult(_registrations.Remove(registration) ? Result.Success() : AccountErrors.RegistrationNotFound);
    }

    private static Error? Take(Func<Error?> read, Action clear)
    {
        var error = read();
        clear();
        return error;
    }
}
