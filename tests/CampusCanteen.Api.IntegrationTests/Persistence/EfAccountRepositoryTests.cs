using CampusCanteen.Domain.Common;
using CampusCanteen.Infrastructure.Persistence.Repositories;

namespace CampusCanteen.Api.IntegrationTests.Persistence;

/// <summary>
/// <see cref="EfAccountRepository"/> on its own (teacher's review MIN-01, step F7): every method against the migrated
/// in-memory SQLite, emails looked up normalised, the unique email index, the staff list's roles and order (R18).
/// </summary>
public sealed class EfAccountRepositoryTests : IDisposable
{
    private readonly CanteenApiFactory _factory = new();

    [Fact]
    public async Task Given_ANewAccount_When_AddingAndSaving_Then_ItIsReadBackById()
    {
        var ana = Account("ana@info.uaic.ro", "Ana Pop", AccountRole.Student);

        var added = await InRepositoryAsync(async (accounts, db) =>
        {
            var result = await accounts.AddAsync(ana);
            await db.SaveChangesAsync();
            return result;
        });

        added.Value.Should().BeSameAs(ana);
        var stored = await InRepositoryAsync((accounts, _) => accounts.GetByIdAsync(ana.Id));
        stored.Value.Email.Should().Be("ana@info.uaic.ro");
        stored.Value.Role.Should().Be(AccountRole.Student);
    }

    [Fact]
    public async Task Given_AnAccountAlreadyStored_When_AddingItAgain_Then_ReturnsDuplicateId()
    {
        var ana = await StoredAsync(Account("ana@info.uaic.ro", "Ana Pop", AccountRole.Student));

        var added = await InRepositoryAsync((accounts, _) => accounts.AddAsync(ana));

        added.Error.Code.Should().Be("Account.DuplicateId");
    }

    [Fact]
    [Trait("Rule", "R15")]
    public async Task Given_AnEmailTaken_When_AddingAnotherAccountWithItInOtherCase_Then_TheSaveIsAConcurrencyConflict()
    {
        await StoredAsync(Account("ana@info.uaic.ro", "Ana Pop", AccountRole.Student));

        var saved = await InRepositoryAsync(async (accounts, db) =>
        {
            await accounts.AddAsync(Account("ANA@info.uaic.ro", "Ana Again", AccountRole.Student));
            return await new EfUnitOfWork(db).SaveChangesAsync();
        });

        saved.Error.Should().Be(ConcurrencyErrors.Conflict);
        (await _factory.InDatabaseAsync(db => db.Accounts.CountAsync())).Should().Be(1);
    }

    [Fact]
    public async Task Given_AnUnknownId_When_GettingById_Then_ReturnsNotFound()
    {
        var unknown = Guid.CreateVersion7();

        var result = await InRepositoryAsync((accounts, _) => accounts.GetByIdAsync(unknown));

        result.Error.Code.Should().Be("Account.NotFound");
    }

    [Fact]
    public async Task Given_AStoredAccount_When_GettingByItsEmailInOtherCaseAndPadded_Then_ReturnsItUntracked()
    {
        var ana = await StoredAsync(Account("ana@info.uaic.ro", "Ana Pop", AccountRole.Student));

        var found = await InRepositoryAsync(async (accounts, db) =>
            (result: await accounts.GetByEmailAsync("  Ana@INFO.uaic.ro "), tracked: db.ChangeTracker.Entries().Count()));

        found.result.Value.Id.Should().Be(ana.Id);
        found.tracked.Should().Be(0);
    }

    [Fact]
    public async Task Given_AnUnknownEmail_When_GettingByEmail_Then_ReturnsNotFound()
    {
        await StoredAsync(Account("ana@info.uaic.ro", "Ana Pop", AccountRole.Student));

        var result = await InRepositoryAsync((accounts, _) => accounts.GetByEmailAsync("ion@info.uaic.ro"));

        result.Error.Code.Should().Be("Account.NotFound");
    }

    [Theory]
    [Trait("Rule", "R15")]
    [InlineData("ana@info.uaic.ro", true)]
    [InlineData("ANA@Info.Uaic.Ro", true)]
    [InlineData("ion@info.uaic.ro", false)]
    public async Task Given_AStoredAccount_When_AskingWhetherAnEmailExists_Then_ItIgnoresCase(string email, bool expected)
    {
        await StoredAsync(Account("ana@info.uaic.ro", "Ana Pop", AccountRole.Student));

        var exists = await InRepositoryAsync((accounts, _) => accounts.ExistsWithEmailAsync(email));

        exists.Should().Be(expected);
    }

    [Fact]
    [Trait("Rule", "R18")]
    public async Task Given_AccountsOfEveryRole_When_GettingStaff_Then_OnlyManagersAndCounterStaffByNameThenEmail()
    {
        await StoredAsync(
            Account("zoe@canteen.example", "Bianca", AccountRole.Manager),
            Account("ana@info.uaic.ro", "Ana Pop", AccountRole.Student),
            Account("admin@canteen.example", "Admin", AccountRole.Administrator, "GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ"),
            Account("bob@canteen.example", "Bianca", AccountRole.CounterStaff),
            Account("carl@canteen.example", "Alex", AccountRole.CounterStaff));

        var staff = await InRepositoryAsync((accounts, _) => accounts.GetStaffAsync());

        staff.Select(account => account.Email).Should().Equal("carl@canteen.example", "bob@canteen.example", "zoe@canteen.example");
    }

    [Fact]
    public async Task Given_AnAccountReadUntracked_When_ChangingUpdatingAndSaving_Then_TheChangeIsStored()
    {
        var bob = await StoredAsync(Account("bob@canteen.example", "Bob", AccountRole.CounterStaff));

        var updated = await InRepositoryAsync(async (accounts, db) =>
        {
            var read = (await accounts.GetByIdAsync(bob.Id)).Value;
            read.ChangeStaff(AccountRole.Manager, isActive: false);
            var result = await accounts.UpdateAsync(read);
            await db.SaveChangesAsync();
            return result;
        });

        updated.IsSuccess.Should().BeTrue();
        var stored = await _factory.InDatabaseAsync(db => db.Accounts.AsNoTracking().SingleAsync());
        stored.Role.Should().Be(AccountRole.Manager);
        stored.IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task Given_ATrackedAccount_When_Updating_Then_ItIsReturnedAsItIs()
    {
        var ana = Account("ana@info.uaic.ro", "Ana Pop", AccountRole.Student);

        var updated = await InRepositoryAsync(async (accounts, db) =>
        {
            db.Accounts.Add(ana);
            return (result: await accounts.UpdateAsync(ana), state: db.Entry(ana).State);
        });

        updated.result.Value.Should().BeSameAs(ana);
        updated.state.Should().Be(EntityState.Added);
    }

    [Fact]
    public async Task Given_AnAccountNeverStored_When_Updating_Then_ReturnsNotFound()
    {
        var ana = Account("ana@info.uaic.ro", "Ana Pop", AccountRole.Student);

        var updated = await InRepositoryAsync((accounts, _) => accounts.UpdateAsync(ana));

        updated.Error.Code.Should().Be("Account.NotFound");
    }

    [Fact]
    [Trait("Rule", "R37")]
    public async Task Given_AStoredStudentWithACart_When_RemovingAndSaving_Then_TheAccountAndTheCartAreGone()
    {
        var ana = await StoredAsync(Account("ana@info.uaic.ro", "Ana Pop", AccountRole.Student));
        await _factory.InDatabaseAsync(db =>
        {
            db.Carts.Add(Domain.Carts.Cart.Create(ana.Id, new DateOnly(2026, 11, 3), null, [new Domain.Carts.CartLine(Guid.CreateVersion7(), 1)], _factory.Clock.GetUtcNow().UtcDateTime).Value);
            return db.SaveChangesAsync();
        });
        var read = await InRepositoryAsync((accounts, _) => accounts.GetByIdAsync(ana.Id));

        var removed = await InRepositoryAsync(async (accounts, db) =>
        {
            var result = await accounts.RemoveAsync(read.Value);
            await db.SaveChangesAsync();
            return result;
        });

        removed.IsSuccess.Should().BeTrue();
        (await _factory.InDatabaseAsync(db => db.Accounts.CountAsync())).Should().Be(0);
        (await _factory.InDatabaseAsync(db => db.Carts.CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task Given_AnAccountNeverStored_When_Removing_Then_ReturnsNotFound()
    {
        var ana = Account("ana@info.uaic.ro", "Ana Pop", AccountRole.Student);

        var removed = await InRepositoryAsync((accounts, _) => accounts.RemoveAsync(ana));

        removed.Error.Code.Should().Be("Account.NotFound");
    }

    public void Dispose() => _factory.Dispose();

    private static Account Account(string email, string name, AccountRole role, string? secret = null) =>
        Domain.Accounts.Account.Create(email, name, "hash (SYNTHETIC)", role, secret).Value;

    private Task<T> InRepositoryAsync<T>(Func<EfAccountRepository, CampusCanteenDbContext, Task<T>> act) =>
        _factory.InDatabaseAsync(db => act(new EfAccountRepository(db), db));

    private async Task<Account> StoredAsync(params Account[] accounts)
    {
        await _factory.InDatabaseAsync(db =>
        {
            db.Accounts.AddRange(accounts);
            return db.SaveChangesAsync();
        });
        return accounts[0];
    }
}
