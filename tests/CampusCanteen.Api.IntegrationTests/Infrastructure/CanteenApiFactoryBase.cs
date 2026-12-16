using CampusCanteen.Api.Common.Auth;
using CampusCanteen.Api.Common.Email;
using CampusCanteen.Api.Features.Accounts.SeedAccounts;
using CampusCanteen.Api.Features.Accounts.SendRegistrationCode;
using CampusCanteen.Api.Features.Accounts.VerifyRegistration;
using CampusCanteen.Domain.Accounts;
using CampusCanteen.Domain.Wallets;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CampusCanteen.Api.IntegrationTests.Infrastructure;

/// <summary>
/// What every test host shares: the <c>Testing</c> environment, the app's <c>DbContext</c> moved onto the test's
/// database, the shared <see cref="TestClock"/> as the API's <see cref="TimeProvider"/>, and a way to read what the API
/// stored. A derived factory says only which SQLite database the API uses (<see cref="ConfigureDatabase"/>).
/// </summary>
public abstract class CanteenApiFactoryBase : WebApplicationFactory<Program>
{
    /// <summary>The password of every account <see cref="CreateClientAsAsync"/> makes.</summary>
    public const string TestPassword = "correct-horse";

    /// <summary>Every administrator's TOTP secret (R17): the RFC 6238 SHA-1 test key in base32.</summary>
    public const string TestTotpSecret = "GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ";

    // Hashing costs ~100 ms (PBKDF2, D42): once per test run, not once per account. Read-only after the first use.
    private static readonly Lazy<string> TestPasswordHash = new(() => new IdentityPasswordHasher().Hash(TestPassword));

    private readonly List<HttpClient> _clients = [];

    /// <summary>The API's clock: Monday 2 Nov 2026, 09:30 Bucharest, until a test moves it.</summary>
    public TestClock Clock { get; } = TestClock.MondayMorning();

    /// <summary>
    /// This host's email folder (D53): the API sends through its real pickup-folder adapter, into a folder of its own that
    /// the factory deletes, so a test reads the code it was sent (<see cref="LatestCodeFor"/>).
    /// </summary>
    public string MailDirectory { get; } = Path.Combine(Path.GetTempPath(), "campus-canteen-tests", Guid.CreateVersion7().ToString("N"));

    /// <summary>The last sign-up code the API emailed to <paramref name="email"/>, or <c>null</c>.</summary>
    public string? LatestCodeFor(string email) => Services.GetRequiredService<PickupFolderMailbox>().LatestCodeFor(email)?.Code;

    /// <summary>
    /// Signs a student up the way a person does (R24, D53): asks for the code through <paramref name="client"/>, reads it
    /// from this host's mail folder and verifies it. It does not sign in. The email must be a university one (R23).
    /// </summary>
    public async Task RegisterStudentAsync(HttpClient client, string email, string name = "Ana Pop", string password = TestPassword)
    {
        ArgumentNullException.ThrowIfNull(client);

        (await client.PostAsJsonAsync("/api/v1/accounts/register/code", new SendRegistrationCodeRequest(email, name, password)))
            .EnsureSuccessStatusCode();
        var code = LatestCodeFor(email);
        (await client.PostAsJsonAsync("/api/v1/accounts/register/verify", new VerifyRegistrationRequest(email, code)))
            .EnsureSuccessStatusCode();
    }

    /// <summary>
    /// Makes a new account with <paramref name="role"/> (straight in the database, as the staff seed does; a student could
    /// register, but one path for every role keeps tests short) and returns a client signed in as it, through the real
    /// sign-in route and cookie. Each call is a different account, so two student clients are two students. The factory
    /// disposes the client.
    /// </summary>
    public async Task<HttpClient> CreateClientAsAsync(AccountRole role)
    {
        var email = $"{role}-{Guid.CreateVersion7():N}@test.example".ToLowerInvariant();
        await AddAccountAsync(email, role);

        var client = CreateClient();
        _clients.Add(client);
        var code = role == AccountRole.Administrator ? CurrentCode() : null;
        (await client.SignInAsync(email, TestPassword, code)).EnsureSuccessStatusCode();
        return client;
    }

    /// <summary>
    /// Puts an account with <see cref="TestPassword"/> straight in the database, without signing in; an administrator gets
    /// <see cref="TestTotpSecret"/>.
    /// </summary>
    public async Task<Account> AddAccountAsync(string email, AccountRole role)
    {
        var secret = role == AccountRole.Administrator ? TestTotpSecret : null;
        var account = Account.Create(email, $"{role} (SYNTHETIC)", TestPasswordHash.Value, role, secret).Value;
        await InDatabaseAsync(db =>
        {
            db.Accounts.Add(account);
            return db.SaveChangesAsync();
        });
        return account;
    }

    /// <summary>The code an authenticator app with <see cref="TestTotpSecret"/> shows at <see cref="Clock"/>'s time (R17).</summary>
    public string CurrentCode() => new TotpCodes(Clock).Current(TestTotpSecret);

    /// <summary>A client signed in as a new student (<see cref="CreateClientAsAsync"/>).</summary>
    public Task<HttpClient> CreateStudentAsync() => CreateClientAsAsync(AccountRole.Student);

    /// <summary>
    /// D66: puts <paramref name="amount"/> RON in the student's wallet (opened if needed), straight in the database, so a
    /// test of an order needs no counter client; the counter's top-up route has its own tests.
    /// </summary>
    public Task FundWalletAsync(Guid studentId, decimal amount) =>
        InDatabaseAsync(async db =>
        {
            var wallet = await db.Wallets.Include(w => w.Entries).FirstOrDefaultAsync(w => w.StudentId == studentId);
            if (wallet is null)
            {
                wallet = Wallet.Open(studentId);
                db.Wallets.Add(wallet);
            }
            else
            {
                db.Entry(wallet).State = EntityState.Modified;
            }

            wallet.TopUp(amount, $"test:{Guid.CreateVersion7()}", Guid.CreateVersion7(), Clock.GetUtcNow().UtcDateTime);
            return await db.SaveChangesAsync();
        });

    /// <summary>D66: the student's balance as stored, from the ledger's rows; 0 with no wallet.</summary>
    public Task<decimal> BalanceAsync(Guid studentId) =>
        InDatabaseAsync(async db =>
            (await db.Wallets.AsNoTracking().Include(w => w.Entries).FirstOrDefaultAsync(w => w.StudentId == studentId))?.Balance ?? 0m);

    /// <summary>
    /// Deletes every daily menu, then the dishes <paramref name="dishIds"/>, straight in the database: the state of an
    /// order line whose dish no longer exists, which the API cannot produce (it refuses to delete a dish on a menu, R13,
    /// and a menu with orders, R14). The orders and their lines stay as they are.
    /// </summary>
    public async Task DeleteDishesAsync(params Guid[] dishIds)
    {
        await InDatabaseAsync(db => db.DailyMenus.ExecuteDeleteAsync());
        await InDatabaseAsync(db => db.MenuItems.Where(item => dishIds.Contains(item.Id)).ExecuteDeleteAsync());
    }

    /// <summary>Runs <paramref name="query"/> on a fresh <see cref="CampusCanteenDbContext"/> to check what the API stored.</summary>
    public async Task<T> InDatabaseAsync<T>(Func<CampusCanteenDbContext, Task<T>> query)
    {
        ArgumentNullException.ThrowIfNull(query);

        using var scope = Services.CreateScope();
        return await query(scope.ServiceProvider.GetRequiredService<CampusCanteenDbContext>());
    }

    /// <summary>Points the app's <see cref="CampusCanteenDbContext"/> at the test's SQLite database (always <c>UseCanteenSqlite</c>, D29).</summary>
    protected abstract void ConfigureDatabase(DbContextOptionsBuilder options);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.UseEnvironment("Testing");

        // The test server speaks plain http://localhost: no redirect, no HSTS, a cookie it sends back (D69). The HTTPS
        // tests put the deployed default back with CanteenApiFactory.HttpsAsDeployed.
        builder.UseSetting("Security:RequireHttps", "false");

        // No machine's .dev-accounts.json (D69): a test seeds its own accounts, also when it runs as Development.
        builder.UseSetting(DevAccountsFile.SettingKey, string.Empty);

        // appsettings.json asks for SMTP, which a test host has no server for (D53).
        builder.UseSetting("Email:Mode", nameof(EmailMode.PickupFolder));

        // D70: the background service would run on its own timer; a test runs its handler by hand (RunNotificationsAsync).
        builder.UseSetting("Notifications:DispatcherEnabled", "false");
        builder.UseSetting("Email:PickupDirectory", MailDirectory);
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<CampusCanteenDbContext>>();
            services.AddDbContext<CampusCanteenDbContext>(ConfigureDatabase);

            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
        });
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _clients.ForEach(client => client.Dispose());
        }

        base.Dispose(disposing);

        if (disposing && Directory.Exists(MailDirectory))
        {
            Directory.Delete(MailDirectory, recursive: true);
        }
    }
}
