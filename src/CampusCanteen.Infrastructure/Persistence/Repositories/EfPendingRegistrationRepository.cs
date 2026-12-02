using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Common;

using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Infrastructure.Persistence.Repositories;

/// <summary>EF Core store of the sign-ups waiting for their code (R24). Same error contract as the interface (D13). It never saves.</summary>
public sealed class EfPendingRegistrationRepository(CampusCanteenDbContext context) : IPendingRegistrationRepository
{
    public async Task<Result<PendingRegistration>> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalized = Account.NormalizeEmail(email);
        var registration = await context.PendingRegistrations.FirstOrDefaultAsync(r => r.Email == normalized, cancellationToken);
        return registration is null ? AccountErrors.RegistrationNotFound : registration;
    }

    public Task<Result<PendingRegistration>> AddAsync(
        PendingRegistration registration, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(registration);

        // The ids are new (D21), so only the email can clash: the unique index refuses it at save (Concurrency.Conflict).
        context.PendingRegistrations.Add(registration);
        return Task.FromResult<Result<PendingRegistration>>(registration);
    }

    public async Task<Result<PendingRegistration>> UpdateAsync(
        PendingRegistration registration, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(registration);

        // Read tracked by GetByEmailAsync: saved as it is, its Version compared at save.
        if (context.Entry(registration).State != EntityState.Detached)
        {
            return registration;
        }

        if (!await context.PendingRegistrations.AnyAsync(r => r.Id == registration.Id, cancellationToken))
        {
            return AccountErrors.RegistrationNotFound;
        }

        context.PendingRegistrations.Update(registration);
        return registration;
    }

    public async Task<Result> RemoveAsync(PendingRegistration registration, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(registration);

        if (context.Entry(registration).State == EntityState.Detached
            && !await context.PendingRegistrations.AnyAsync(r => r.Id == registration.Id, cancellationToken))
        {
            return AccountErrors.RegistrationNotFound;
        }

        context.PendingRegistrations.Remove(registration);
        return Result.Success();
    }
}
