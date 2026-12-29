---
name: efcore-sqlite-repositories
description: Implements and changes CampusCanteen persistence with EF Core + SQLite behind the domain's repository, read and unit-of-work interfaces, without changing any slice or handler. Covers the DbContext, entity configurations, the automatic Version concurrency token, UTC dates, unique and filtered indexes, read-only projections for queries and DI. Use when persistence code under src/CampusCanteen.Infrastructure is created or changed, when a domain type must be mapped to the database, or when a query needs a read interface implemented.
---

# efcore-sqlite-repositories: persistence behind the same interfaces

The repository and read interfaces in `CampusCanteen.Domain`, and `IUnitOfWork`, are the contract; this skill implements them. A persistence change never needs a slice or handler change.

## Context (read this instead of exploring)

- **Packages:** `Microsoft.EntityFrameworkCore.Sqlite` 11.0.1 (.NET 11, D50), referenced by `CampusCanteen.Infrastructure` only; versions in `Directory.Packages.props`.
- **DbContext:** `src/CampusCanteen.Infrastructure/Persistence/CampusCanteenDbContext.cs`: `MenuItems`, `DailyMenus`, `Orders`, `Accounts`, `PendingRegistrations` (D53), `PendingPasswordResets` (D58), `Carts` (D60), `DishRatings` (D65), `Wallets` (D66), `Notifications`, `WaitlistEntries` (D70), `FavouriteDishes` (R43), `AccountSessions` (R44, D78); `AuditEntries` (R45, D78); `ApplyConfigurationsFromAssembly`; the UTC `DateTime` convention; `Version` stamped in `SaveChangesAsync` on `DailyMenuEntry`, `PickupSlot`, `Order`, `Wallet`, `PendingRegistration` and `PendingPasswordReset` (D14).
- **Mapped today** (`Persistence/Configurations/`): `MenuItem` (since AL1 also `Description`, required, empty when none, max 300, R21; and `Allergens`, the `[Flags]` enum as one integer, R22: no join table, values never renumbered), `DailyMenu`, `DailyMenuEntry`, `PickupSlot`, `Order`, `OrderLine`, `Account` (D42: email unique `NOCASE`, role as a number, no concurrency token; `IsActive` with database default `true` for the rows older than the column, and `ValueGeneratedNever` (rule 9); `TotpSecret` nullable, R17; `SecurityStamp` (R26, D58) required, max 64, default `''` with `ValueGeneratedNever` for the rows older than the column, migration `AddPasswordChange`, M1's; D68: `PreferredLanguage` nullable, max 8, and `HiddenAllergens` the `Allergens` flags as one integer, default 0 with `ValueGeneratedNever`, migration `AddProfile`, M1's), `ForecastLogEntry` (telemetry, D37, from `CampusCanteen.Forecasting`), and `SoldOutRefusal` (R19, D47: key `(MenuDate, MenuItemId, StudentId)`, no foreign key, no token), `PendingRegistration` (R24, D53: email unique `NOCASE`, the password and code hashes, `SentAtUtc`, `ExpiresAtUtc`, `FailedAttempts`, a `Version` token so two wrong codes at once cannot both save; migration `AddPendingRegistrations`, M1's, whose class EF Core 11 named `_20261202013241_AddPendingRegistrations`). `Cart` (R28, D60: unique (`StudentId`, `MenuDate`), `StudentId` → `Accounts` with cascade, `PickupStart` nullable, no token (the last save wins); its lines a JSON column `Lines` through `ComplexCollection<List<CartLine>, CartLine>("_lines", lines => lines.ToJson("Lines"))` on the field, with `Ignore(cart => cart.Lines)`, and `Cart.Replace` swaps in a new list so the change is seen; migration `AddCarts`, M1's). `PendingPasswordReset` (R25, D58: one per account, a unique `AccountId` → `Accounts` with cascade, the code's hash, `SentAtUtc`, `ExpiresAtUtc`, `FailedAttempts`, a `Version` token as `PendingRegistration`'s; migration `AddPasswordChange`). `DishRating` (R31, D65: unique (`OrderId`, `MenuItemId`), `OrderId` → `Orders` with cascade, an index on `MenuItemId`, no foreign key to the dish, no token (the last rating wins); migration `AddDishRatings`, M1's). `Wallet` (R33, D66: unique `StudentId`, **no foreign key to the account** (as orders: the ledger outlives a deleted account, D68), a `Version` token; `Balance` ignored, the sum of its entries) and `WalletEntry` (`WalletEntries`: required `WalletId` → `Wallets` with cascade, `Kind` as a number, `Amount` a signed decimal stored as text as `MenuItems.Price`, `Reference` unique, max 100, an index on `OrderId`, `ByAccountId` nullable); `Order.Payment` as a number (`AtCounter` = 0, the column's default for older rows), `Order.Total` ignored; `OrderLine.UnitPrice` a decimal, `OrderLine.Total` ignored (migration `AddWallets`, M1's, whose `Up` also sets each existing line's price from its dish). Tables `MenuItems`, `DailyMenus`, `DailyMenuEntries`, `PickupSlots`, `Orders`, `OrderLines`, `Accounts`, `ForecastLogs`, `SoldOutRefusals`, `PendingRegistrations`, `PendingPasswordResets`, `Carts`, `DishRatings`, `Wallets`, `WalletEntries`, `Notifications`, `WaitlistEntries`, `FavouriteDishes` (R43: unique (`StudentId`, `MenuItemId`), `StudentId` → `Accounts` and `MenuItemId` → `MenuItems`, both cascade, `CreatedAtUtc`, no token; migration `AddFavourites`, made by M5 without asking M1 first, reviewed and kept by M1 on 21 Dec), `AccountSessions` (R44, D78: `Device` max 100 and nullable, `SignedInAtUtc`, `LastSeenAtUtc`, an index on `AccountId` → `Accounts` with cascade, no token; migration `AddSessions`, the same), `AuditEntries` (R45, D78: `AuditEntry`, `Action` and `Role` as numbers, `TargetLabel` max 200, `Amount` and `PreviousAmount` decimals, an index on `AtUtc`, **no foreign key** (an entry outlives the accounts, dishes and menus it names) and no token; migration `AddAuditLog`, the same). `Notification` (D70: `AccountId` → `Accounts` with cascade, `Kind` and `EmailState` as numbers, the kind's values as nullable columns, `DishName` max 200, `IsRead` ignored; indexes (`AccountId`, `CreatedAtUtc`), `EmailState`, `OrderId`, and `IX_Notifications_OneReminderPerDay`, unique (`AccountId`, `MenuDate`) filtered to the `CutoffReminder` kind; no token) and `WaitlistEntry` (R41: `StudentId` → `Accounts` with cascade, no foreign key to the dish, unique (`StudentId`, `MenuDate`, `MenuItemId`), an index on (`MenuDate`, `MenuItemId`); no token); `Account.EmailNotifications`, the kinds as one integer, default 0 with `ValueGeneratedNever` (migration `AddNotifications`, M1's).
- **Repositories and readers** (`Persistence/Repositories/`): `EfMenuItemRepository`, `EfDailyMenuRepository`, `EfOrderRepository`, `EfAccountRepository` (reads `AsNoTracking`, `UpdateAsync` attaches the changed account, as `EfMenuItemRepository`; `GetStaffAsync` by name then email; emails looked up through `Account.NormalizeEmail`; `RemoveAsync` (D68) `Remove`s the untracked account, its cart and password reset going by the database's cascade in the same save), `EfStudentAccountsReader` (`IStudentAccountsReader`, D68: students only, the search a `LIKE` with `\` escaping `%`, `_` and itself, the count then the page by name then email), `EfOrderRepository.HasOrderToCollectAsync` (R37: `Placed`, today or later), `EfWalletRepository` (D66: `GetByStudentIdAsync` tracked with its entries, ordered in the `Include` by `CreatedAtUtc` then `Id` (oldest first, as `Wallet.Entries` promises; without it SQLite returned them in any order, W2); `AddAsync` refuses a student who has one, `Wallet.AlreadyExists`, a racing one left to the unique index; `UpdateAsync` marks a tracked `Unchanged` wallet `Modified`, as `EfOrderRepository`, since a new entry changes no column of the wallet and its `Version` must still be checked), `EfDishRatingRepository` (`GetForOrderAsync` tracked, so a changed rating saves as it is; `AddAsync` leaves a clash to the unique index), `EfNotificationRepository` (D70: `AddAsync` of many, `GetUnreadAsync` tracked, `RemoveForOrderAsync` loads and removes; R42: `GetPendingEmailsAsync` tracked, oldest first, `GetStudentsToRemindAsync` the day's carts of active students with no active order and no reminder, then those holding a dish, read in memory since the lines are one JSON column), `EfNotificationsReader` (newest first by `CreatedAtUtc` then `Id`, the two counts then the page: 3 round trips), `EfFavouriteDishRepository` (R43: `GetForStudentAsync` untracked, newest first; `AddAsync` leaves a clash to the unique index; `RemoveAsync` loads and removes, never fails), `EfAccountSessionRepository` (R44: reads untracked, `GetForAccountAsync` by last active newest first; `RemoveAsync`, `RemoveForAccountAsync(accountId, keep)` and `RemoveExpiredAsync` load the rows and `Remove` them, in the caller's save; `SeenAsync` the one write outside the unit of work, an `ExecuteUpdate` of `LastSeenAtUtc`, so `SessionCheck`'s hourly write needs no save), `EfAuditLogRepository` (R45: `AddAsync` only, in the caller's save), `EfAuditLogReader` (`IAuditLogReader`: a UTC range over the `AtUtc` index, newest first then by id, the actor's name and email and the target's email scalar subqueries on `Accounts` by id, `null` once deleted; a page is the count then the rows, 2 round trips; the whole period for the CSV 1), `EfWaitlistRepository` (R41: `GetWaitingAsync` tracked, oldest first; removals load and remove, as carts), `EfCartRepository` (`GetAsync` tracked; `GetForStudentAsync` untracked, by date, for D68's export; `RemoveAsync` and `RemoveBeforeAsync` load and `Remove` the rows, never `ExecuteDelete`, so they belong to the caller's one save), `EfPendingRegistrationRepository` (`GetByEmailAsync` **tracked**, as a command reads it; `AddAsync` leaves a clashing email to the unique index; `UpdateAsync`, `RemoveAsync`), `EfPendingPasswordResetRepository` (R25, the same shape by `GetByAccountIdAsync`; a missing reset is `Account.CodeWrong`, R25's own answer, so the handler returns it as it is), `EfStudentOrdersReader` (`IStudentOrdersReader`, the model for a paged reader; each line's `Liked` from a correlated subquery on `DishRatings`), `EfDayOrdersReader` (`IDayOrdersReader`, one date's orders not cancelled, the student's and dishes' names from correlated subqueries, ordered in SQL), `EfDailyReportReader` (`IDailyReportReader`; the menu, then `ReportQueries.Demand` and `TurnedAway` for the day: 3 round trips), `EfPeriodReportReader` (`IPeriodReportReader`; the dishes served on the period's menus, `ReportQueries.Demand`, `TurnedAway` and the ratings, the days and the dishes both built from those rows: 4 round trips; each dish's `ThumbsUp` and `Ratings` from `DishRatings` joined to `Orders` by the order's menu date), `EfWalletHistoryReader` (`IWalletHistoryReader`, D66: the student's entries through `Wallets.SelectMany(Entries)`, the balance a SQL `SumAsync`, the count, then the page newest first with each entry's order date from a correlated subquery: 3 round trips), `EfTakingsReader` (`ITakingsReader`, D66: the order entries joined to `Orders`, summed per menu date, status and kind, and the picked-up `AtCounter` lines' `UnitPrice * Quantity` per menu date, both in SQL; the days built from those rows: 2 round trips), `EfStudentSpendingReader` (`IStudentSpendingReader`, R38: `PaidLines`, the lines of the student's `Wallet` orders not cancelled and `AtCounter` orders picked up, by menu date, each `UnitPrice * Quantity`; summed per order and per dish in SQL, each dish's name a scalar subquery, `null` when the dish is gone; the months and the top dishes built from those rows: 2 round trips, 1 and `StudentSpending.None` when nothing counts); **a `decimal` sum or product runs in SQL** (EF Core's own SQLite functions), though the column is text; `Persistence/Queries/DemandQueries.CountedLines` is the D6 demand rule (not cancelled; each line carries its `StudentId`), the start of every portion count, and `DemandQueries.TurnedAway` the R19 one (refusals of students with no counted line of that dish and date), read by `EfDailyReportReader` and `EfDishDemandSource`; `Persistence/EfUnitOfWork.cs` (`SaveChangesAsync`, `Reset`); `Queries/EfDemandSeriesSource` (the forecast's daily totals, summed in SQL from `CountedLines`); `Queries/EfForecastLogReader` (`IForecastLogReader`, D51: the `ForecastLogs` rows of a UTC range over the `AtUtc` index, oldest first, untracked); `Persistence/EfForecastLog` (writes one log row in its **own** scope and save, outside the unit of work, and only logs a warning when the write fails: the one deliberate exception to "a repository never saves", because it is telemetry, not business state); `Persistence/EfSoldOutLog` (`ISoldOutLog`, R19) the same way: its own scope, skips a refusal already recorded, a lost race on the key is a warning. All registered Scoped in `src/CampusCanteen.Infrastructure/DependencyInjection.cs`.
- **Database:** `Data Source=canteen.db` (`ConnectionStrings:Canteen`), created and brought up to date by the migrations in `Persistence/Migrations` at startup (`MigrateDatabase()`, D23), opened through `DependencyInjection.UseCanteenSqlite` (no connection pooling, D29); integration tests use in-memory SQLite the same way.
- **Contract source:** each interface's XML docs in `src/CampusCanteen.Domain/<Aggregate>/I<Aggregate>Repository.cs`; error codes in `<Aggregate>Errors`; README §9.2 (SQLite design), §15 (D13, D14, D21, D23).
- **Don't open:** `src/CampusCanteen.Api/Features/` (nothing there changes), `coverage/`, `bin/`, `obj/`.

## When to use

- Creating or changing anything under `src/CampusCanteen.Infrastructure/Persistence/`, and the repository interfaces' XML docs when they describe what persistence does.
- Mapping a new aggregate, adding an index, or adding a repository method's EF implementation.
- Implementing a read interface a query needs (a report, a student's orders, the daily demand series).

Run it after `cqrs` (handlers and `IUnitOfWork` must exist). Not for slices or tests.

## Packages

- `Microsoft.EntityFrameworkCore.Sqlite` **11.0.1** in `Directory.Packages.props`, referenced by `CampusCanteen.Infrastructure` only.
- Every `Microsoft.*` package of the 11.0 line that we reference directly stays on the **same patch version**, or restore fails with a downgrade error. It may be newer than the installed runtime (11.0.1 checked on runtime 11.0.0). **Never reference a `Microsoft.Extensions.*.Abstractions` package** (`DependencyInjection`, `Configuration`, `Options`, `Logging`): .NET 11 provides them, and an explicit reference fails restore with NU1510 under warnings as errors (D50).
- `Microsoft.EntityFrameworkCore.Design` (same patch) is referenced by `CampusCanteen.Api` only, with `PrivateAssets="all"`: `dotnet ef` needs it in the startup project.
- **Migrations (D23, since Sprint 5):** `Persistence/Migrations/`, applied at startup by `MigrateDatabase()`. Claude never runs `dotnet ef` and never writes or edits a migration (denied in `.claude/settings.json`); migrations are M1's. A model change is described in the PR (tables, columns, indexes) with the command for M1: `dotnet ef migrations add <Name> --project src/CampusCanteen.Infrastructure --startup-project src/CampusCanteen.Api --output-dir Persistence/Migrations`. Until M1 adds it, the API and the integration tests fail on the pending model change; that is expected, and the PR waits for it. `.editorconfig` marks the folder `generated_code = true` (the migration file has no `<auto-generated />` header, so the analyzers would fail the build on it); never hand-edit a migration to satisfy an analyzer.

## Layout

```text
src/CampusCanteen.Infrastructure/
  Persistence/
    CampusCanteenDbContext.cs            DbSets, ApplyConfigurationsFromAssembly, conventions, Version stamping
    Configurations/<Entity>Configuration.cs   one IEntityTypeConfiguration<T> per entity
    Repositories/Ef<Aggregate>Repository.cs   implements I<Aggregate>Repository
    Repositories/Ef<Name>Reader.cs        implements a read interface for a query (I<Name>Reader)
    EfUnitOfWork.cs                       implements IUnitOfWork
    UtcDateTimeConverter.cs               ValueConverter<DateTime, DateTime>
    Migrations/                           M1's EF Core migrations and the model snapshot (generated, never hand-edited)
  DependencyInjection.cs                  AddInfrastructure(services, configuration) + MigrateDatabase(app services)
```


## Mapping rules

1. **Keys (D21):** every entity: `builder.HasKey(x => x.Id); builder.Property(x => x.Id).ValueGeneratedNever();`. Ids come from the domain (`Guid.CreateVersion7()`). Without `ValueGeneratedNever`, EF treats a new child with an id as already saved and sends an `UPDATE` instead of an `INSERT`.
2. **Tables:** plural names: `MenuItems`, `DailyMenus`, `DailyMenuEntries`, `PickupSlots`, `Orders`, `OrderLines`. Only aggregates with a repository are mapped.
3. **Value objects:**
   - `Price` → one column through a value converter: `HasConversion(p => p.Amount, v => Price.Create(v).Value)`;
   - `PickupWindow` → `ComplexProperty` with columns `WindowStart`, `WindowEnd`.
4. **Child collections:** `HasMany(m => m.Entries).WithOne().HasForeignKey("DailyMenuId").IsRequired().OnDelete(DeleteBehavior.Cascade)` and `Navigation(m => m.Entries).HasField("_entries").UsePropertyAccessMode(PropertyAccessMode.Field)`; the same for `Slots` / `_slots`.
   - **`.IsRequired()` is mandatory:** a shadow foreign key is nullable by default, which makes the relationship optional. A dish or slot removed from the menu then stays in its table with `DailyMenuId = NULL` instead of being deleted, and survives the menu's cascade delete.
   - `DailyMenuEntry.MenuItemId` is a foreign key to `MenuItems` with `DeleteBehavior.Restrict` (R13 at database level too).
5. **Constructors:** EF binds a constructor whose parameters match scalar or converted properties only. When an entity's constructor takes a navigation or a complex type, add a `private` constructor for EF with the scalar parameters, set the rest to empty lists or `null!`, and mark it `// For EF Core materialisation only.` Domain setters stay private.
6. **Unique indexes:**
   - `DailyMenus.Date` (R9);
   - `MenuItems.Name` with `UseCollation("NOCASE")` (R12, case-insensitive);
   - `Orders (StudentId, MenuDate)` filtered to active orders (R11): `.HasFilter($"\"Status\" <> {(int)OrderStatus.Cancelled}")`. Build a filter from the enum, never a bare number; an enum stored as a number has explicit values in the domain (`Cancelled = 1`) and is never renumbered.
7. **Concurrency token (D14):** a `Guid` shadow property `Version`, `.IsConcurrencyToken()`, on every entity whose concurrent writes could break a rule:
   - **counters** a race could overshoot: `DailyMenuEntry` (portions, R4) and `PickupSlot` (bookings, R3);
   - **aggregates with a status state machine**: `Order`. Two requests that both read it as `Placed` would otherwise both pass the domain's transition check and both save (a cancel that releases stock and a pickup that hands the food out), last write wins. With the token, the second save is a `Concurrency.Conflict` (409).

   `SaveChangesAsync` is overridden to set `Version = Guid.NewGuid()` on every `Added` or `Modified` entry of those types (`StampVersions()`); a new type with a token is added there in the same change. The domain never sees it. Before mapping an aggregate, ask: can two requests read the same state and both make a change that is valid alone but wrong together? If yes, it gets a token and a two-`DbContext` test (`integration-testing`).
8. **UTC (README §9):** in `ConfigureConventions`, every `DateTime` uses `UtcDateTimeConverter` (`v => v`, `v => DateTime.SpecifyKind(v, DateTimeKind.Utc)`): SQLite returns `Unspecified`, and the domain rejects non-UTC instants.
9. **A database default never makes a value store-generated:** a column that needs a default (so a migration can fill the rows that exist) gets `.HasDefaultValue(x).ValueGeneratedNever()`; the domain always sets the value. Without `ValueGeneratedNever`, EF Core leaves the column out of the `INSERT` when the value equals its sentinel and reads it back with `INSERT … RETURNING`: under parallel inserts on a file database that failed at once with `database is locked` (B4a, `Accounts.IsActive`), and for a `bool` default `true` an inserted `false` would become `true`.

## Repository and unit-of-work contract (D13)

- `EfUnitOfWork.Reset()` detaches every tracked entry, so a retried command (D1) reads fresh rows and fresh `Version`s.
- Error codes are **exactly** those in the interface's XML docs and its hand-written fake: `NotFound`, `DuplicateId`, `AlreadyPublished`, and so on. Never `null`, never an exception for an expected failure.
- **The interface docs promise only what the mapping can detect.** `UpdateAsync` on a tracked entity returns it unchanged, so a conflict can only come from `EfUnitOfWork.SaveChangesAsync`, and only where a concurrency token or a constraint sees it:
  - `MenuItem` has **no** token (D14): a delete by another request, or its name taken meanwhile, is a `Concurrency.Conflict`; two edits at the same time are last-write-wins;
  - `DailyMenu`: a stale `Version` on one of its dishes or slots, or one of them removed meanwhile, is a `Concurrency.Conflict` (R5);
  - `Order`: a status changed by another request since it was read (its `Version`) is a `Concurrency.Conflict`.

  Never write "when another request changed it" for an aggregate without a token. When the mapping and an interface doc disagree, correct the doc in `CampusCanteen.Domain` in the same change (XML docs only; no domain code).
- A repository **never calls `SaveChangesAsync`**. `AddAsync` checks what the interface promises (e.g. `AnyAsync(m => m.Date == menu.Date)` → `DailyMenu.AlreadyPublished`), then `context.Add`. `UpdateAsync` confirms the entity is tracked or exists. `DeleteAsync` finds and removes. **An aggregate whose children can change without its own columns** (an order's lines, R20) is set `Modified` by its `UpdateAsync` when it is tracked `Unchanged` (`EfOrderRepository`): otherwise EF Core writes only the child rows, the root's `Version` is never compared, and two concurrent changes of one order both save.
- Reads used by commands (`GetByIdAsync`, `GetByDateAsync`) are **tracked** and `Include` the children. **When the domain promises an order for a child list** ("oldest first", a ledger), the `Include` orders it (`Include(w => w.Entries.OrderBy(e => e.CreatedAtUtc).ThenBy(e => e.Id))`): SQLite returns child rows in no fixed order, and W1's wallet test failed now and then on it (`PROMPTS.md` 115, improvement 30). Lists for queries (`GetAllAsync`) use `AsNoTracking()` and keep the ordering the interface states.
- `EfUnitOfWork.SaveChangesAsync`:
  - `DbUpdateConcurrencyException` → `ConcurrencyErrors.Conflict` (R5, 409);
  - a SQLite constraint violation (`SqliteException` with `SqliteErrorCode == 19`, inside `DbUpdateException`) → `ConcurrencyErrors.Conflict`, because a racing request got there first;
  - anything else is a bug and is not caught.

## Read interfaces (queries)

- A query never gets `DbContext` (README §8): it gets a read interface declared in the domain, and this skill implements it as `Ef<Name>Reader`, registered Scoped next to the repositories.
- Every read is `AsNoTracking()` and `Select`s straight into the interface's records: no aggregate is materialised for a report (`GetDailyReport`, UC-09).
- Filtering, ordering and paging run in SQL (`Where`, `OrderBy`, `Skip`/`Take`), with a stable order (date, then id) so pages never overlap.
- **The one exception is a ranking over rows already summed in SQL and bounded by the request** (a student's paid dishes, `EfStudentSpendingReader.Top`: amount, portions, name, then id, cut to the number asked): those few rows are ordered and cut in memory by a static method, because the order mixes a decimal sum (text in SQLite) with a name compared as the API compares it (`StringComparer.OrdinalIgnoreCase`, no name last). A new ranking ends its order in the id, so equal rows never swap, and the interface's XML doc states the order in full. `EfPeriodReportReader.Dishes` is the older case and not the model: it orders its summed rows in memory by name only, with no cut and no id to end on. SQLite returns grouped rows in the order of the group's key, so when the rows were grouped by that id no test can make the last `ThenBy(id)` fail: the clause stays, because SQL promises no order, and the reader's test says it pins the outcome only. Never for a list that pages or can grow without limit.
- **Proven to translate on SQLite** (one `SELECT` each, pinned by `EfStudentSpendingReader`'s test): a `GroupBy` on a composite key that holds the parent's id (`new { line.OrderId, line.MenuDate, line.Payment }`) after `SelectMany`, and a name looked up by the **group's key** inside the grouped `Select` (`context.MenuItems.Where(item => item.Id == dish.Key).Select(item => item.Name).FirstOrDefault()`), which is a scalar subquery, not `APPLY`.
- **A reader method over ~30 lines is split into named projections** (F4, teacher's review MIN-06): one private `IQueryable` per figure (`MenuOn(date)`, `ServedDishes(from, to)`, `RatingsPerDish(from, to)`), counts two readers share in `Persistence/Queries/ReportQueries` (`Demand`, per day, dish and status, with `Value`, the lines' `UnitPrice * Quantity` summed in SQL, which gives the reports' `NoShowValue`, Sprint 9 item 2; `TurnedAway`, per day and dish; their rows `DemandCount` and `TurnedAwayCount`), and static methods that build the records from the rows read; the public method reads as a list of steps. Every sum stays in SQL (grouped rows, never a whole table pulled with `AsEnumerable`), and a split never adds a round trip: each reader's own test pins its count (`integration-testing`, `CountedReads`). Read the counts once for every figure that needs them (the period report read demand twice, for its days and its dishes, until F4).
- Portions are always counted from `DemandQueries.CountedLines` (D6), which feeds both `GetDailyReport` and the forecast's daily series (README §8.4, §10), so they always count the same way. Its rows are a class with `init` properties, not a positional record: EF Core translates queries on member-init types only.
- A read never fails for "no rows": it returns an empty list.
- **Write a reader whose parameters are `from` and `to` in method syntax** (`Where`, `SelectMany`, `GroupBy`): inside a query expression `from` is a keyword, so `order.MenuDate >= from` fails to compile with CS1525.
- **A subquery inside a nested projection refers only to the row it is in** (the line, through its own key, `EF.Property<Guid>(line, "OrderId")`), never to the outer row (`order.Id`): that needs SQL `APPLY`, which SQLite does not have, and every call of the reader is a 500 (`Translating this query requires the SQL APPLY operation`), even with no rows. A lookup by the outer row goes in its own query, or joins on the child's key.

## DI and startup

- `AddInfrastructure(this IServiceCollection services, IConfiguration configuration)`:
  - `AddDbContext<CampusCanteenDbContext>(o => o.UseCanteenSqlite(configuration.GetConnectionString("Canteen")))`. **Always `UseCanteenSqlite`, never `UseSqlite` directly** (tests too): it turns connection pooling off, because under parallel requests the reset of a pooled SQLite connection failed now and then with `SQLite Error 5`, a 500 (D29);
  - repositories and `EfUnitOfWork` as **Scoped**.
- `appsettings.json`: `"ConnectionStrings": { "Canteen": "Data Source=canteen.db" }` (`*.db` is gitignored).
- `Program.cs` passes `builder.Configuration` and calls `app.Services.MigrateDatabase()` once after `Build()`.

## Example

```csharp
internal sealed class DailyMenuConfiguration : IEntityTypeConfiguration<DailyMenu>
{
    public void Configure(EntityTypeBuilder<DailyMenu> builder)
    {
        builder.ToTable("DailyMenus");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedNever();
        builder.HasIndex(m => m.Date).IsUnique();

        // IsRequired: a child removed from the menu is deleted, not left behind with a NULL DailyMenuId.
        builder.HasMany(m => m.Entries).WithOne().HasForeignKey("DailyMenuId").IsRequired().OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(m => m.Entries).HasField("_entries").UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany(m => m.Slots).WithOne().HasForeignKey("DailyMenuId").IsRequired().OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(m => m.Slots).HasField("_slots").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
```

```csharp
public async Task<Result<DailyMenu>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
{
    var menu = await context.DailyMenus
        .Include(m => m.Entries)
        .Include(m => m.Slots)
        .FirstOrDefaultAsync(m => m.Id == id, cancellationToken);

    return menu is null ? DailyMenuErrors.NotFound(id) : menu;
}
```

## Done when

- [ ] `git diff --stat` shows **no** change under `src/CampusCanteen.Api/Features/`.
- [ ] `dotnet build` passes with 0 warnings (CA1502 included).
- [ ] The integration tests pass, and the whole Postman collection passes with Newman on a fresh `canteen.db`.
- [ ] Removing a child from its aggregate deletes its row, and deleting an aggregate deletes its children (no rows left with a `NULL` foreign key).
- [ ] A schema change is described in the PR for M1, with the `dotnet ef migrations add` command; the tests pass once M1's migration is in.
- [ ] README updated in the same change: §8.2 layout, §9.2 (tokens, indexes, what the database enforces), §15 when a decision changes.
- [ ] If the change made anything in *Context* untrue (a new table, repository or reader), *Context* is updated in the same change.
- [ ] If the run went wrong somewhere (wrong output, a missing rule), the skill is fixed too and the skill log (`docs/prompts/`, the sprint's file) says what changed and why (D26).
