using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Audit;
using CampusCanteen.Domain.Carts;
using CampusCanteen.Domain.DailyMenus;
using CampusCanteen.Domain.Favourites;
using CampusCanteen.Domain.MenuItems;
using CampusCanteen.Domain.Notifications;
using CampusCanteen.Domain.Orders;
using CampusCanteen.Domain.Ratings;
using CampusCanteen.Domain.Waitlists;
using CampusCanteen.Domain.Wallets;
using CampusCanteen.Forecasting;

using Microsoft.EntityFrameworkCore;

namespace CampusCanteen.Infrastructure.Persistence;

/// <summary>
/// The SQLite database behind the repositories. Only aggregates with a repository are mapped.
/// Every stock, slot or order change gets a new <c>Version</c> on save, so two concurrent writes on the same dish entry,
/// pickup slot or order cannot both succeed (R5, D14).
/// </summary>
public sealed class CampusCanteenDbContext(DbContextOptions<CampusCanteenDbContext> options) : DbContext(options)
{
    /// <summary>
    /// Name of the concurrency-token shadow property on <see cref="DailyMenuEntry"/>, <see cref="PickupSlot"/> and
    /// <see cref="Order"/>.
    /// </summary>
    public const string VersionProperty = "Version";

    public DbSet<MenuItem> MenuItems => Set<MenuItem>();

    public DbSet<DailyMenu> DailyMenus => Set<DailyMenu>();

    public DbSet<Order> Orders => Set<Order>();

    /// <summary>Who signs in, and as what (D42).</summary>
    public DbSet<Account> Accounts => Set<Account>();

    /// <summary>Student sign-ups waiting for their code (R24, D53).</summary>
    public DbSet<PendingRegistration> PendingRegistrations => Set<PendingRegistration>();

    /// <summary>Students' password resets waiting for their code (R25, D58).</summary>
    public DbSet<PendingPasswordReset> PendingPasswordResets => Set<PendingPasswordReset>();

    /// <summary>The students' carts, one per student and menu date (D60).</summary>
    public DbSet<Cart> Carts => Set<Cart>();

    /// <summary>The students' dish ratings, one per order and dish (R31, D65).</summary>
    public DbSet<DishRating> DishRatings => Set<DishRating>();

    /// <summary>The students' wallets and their ledgers (D66).</summary>
    public DbSet<Wallet> Wallets => Set<Wallet>();

    /// <summary>The students' notifications, also the outbox (D70).</summary>
    public DbSet<Notification> Notifications => Set<Notification>();

    /// <summary>The waitlists for sold-out dishes (D70).</summary>
    public DbSet<WaitlistEntry> WaitlistEntries => Set<WaitlistEntry>();

    public DbSet<FavouriteDish> FavouriteDishes => Set<FavouriteDish>();

    public DbSet<AccountSession> AccountSessions => Set<AccountSession>();

    /// <summary>The audit log of staff actions (R45, D78): only ever added.</summary>
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();

    /// <summary>The forecast log (README §10.8, D37): telemetry, written by <c>EfForecastLog</c> only.</summary>
    public DbSet<ForecastLogEntry> ForecastLogs => Set<ForecastLogEntry>();

    /// <summary>Demand a sold-out dish turned away (R19, D47): written by <c>EfSoldOutLog</c> only.</summary>
    public DbSet<SoldOutRefusal> SoldOutRefusals => Set<SoldOutRefusal>();

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        StampVersions();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        StampVersions();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CampusCanteenDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);

        // SQLite gives DateTime back as Unspecified; the domain only accepts UTC instants (README §9).
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    /// <summary>
    /// A new Version for every added or changed dish entry, pickup slot, order, wallet, pending registration and pending password reset. EF Core then updates
    /// <c>WHERE Version = @original</c>; 0 rows affected becomes a concurrency conflict (README §9.2).
    /// </summary>
    private void StampVersions()
    {
        var stamped = ChangeTracker.Entries()
            .Where(entry => entry.Entity is DailyMenuEntry or PickupSlot or Order or Wallet or PendingRegistration or PendingPasswordReset)
            .Where(entry => entry.State is EntityState.Added or EntityState.Modified);

        foreach (var entry in stamped)
        {
            entry.Property(VersionProperty).CurrentValue = Guid.NewGuid();
        }
    }
}
