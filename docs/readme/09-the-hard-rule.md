*[CampusCanteen](../../README.md) · README §9 · [all chapters](../../README.md#chapters)*

# 9. The hard rule: stock never goes negative

## 9.1 What happens when two students want the last portion

```mermaid
sequenceDiagram
    autonumber
    actor A as Student A
    actor B as Student B
    participant API as PlaceOrder handler
    participant DB as SQLite

    A->>API: POST /api/v1/orders (last portion of soup)
    B->>API: POST /api/v1/orders (same dish)
    API->>DB: read entry for A (PortionsLeft 1, Version v1)
    API->>DB: read entry for B (PortionsLeft 1, Version v1)
    API->>DB: A - UPDATE set PortionsLeft 0, Version v2 WHERE Version = v1
    DB-->>API: 1 row affected, commit
    API-->>A: 201 Created
    API->>DB: B - UPDATE set PortionsLeft 0, Version v3 WHERE Version = v1
    DB-->>API: 0 rows affected (DbUpdateConcurrencyException)
    Note over API: reset, re-read, retry once - PortionsLeft is 0
    API-->>B: 409 Conflict (DailyMenu.SoldOut)
```

## 9.2 Design notes for SQLite

- **SQLite cannot generate concurrency tokens.** SQL Server has `rowversion`, which the database updates by itself; the EF Core SQLite provider lists database-generated concurrency tokens as [not supported](https://learn.microsoft.com/ef/core/providers/sqlite/limitations). The brief requires a `Version` on the menu entry, so we keep one, but **nobody writes it by hand** (decision D14):
  - `Version` is an EF Core **shadow property** (`Guid`) on `DailyMenuEntry` and `PickupSlot` (since Sprint 2), on `Order` (since Sprint 4) and on `Wallet` (since Sprint 8, D66), configured with `.IsConcurrencyToken()`. It does not exist in the domain classes. Checked with two `DbContext`s on one database: the second save of the same entry returns `Concurrency.Conflict` and `PortionsLeft` stays at 0.
  - The `DbContext` overrides `SaveChangesAsync`: every `Added` or `Modified` entry of those types gets `Version = Guid.NewGuid()` before saving.
  - EF Core then adds `AND Version = @original` to each `UPDATE`; 0 rows affected → `DbUpdateConcurrencyException`.
- The Unit of Work catches `DbUpdateConcurrencyException` and turns it into `Result.Failure(Errors.Concurrency.Conflict)`. **Exceptions do not escape the handler for expected errors.**
- **Retry (D1):** after a conflict, the entities EF Core is tracking are stale. The handler calls `IUnitOfWork.Reset()` (clears the change tracker), reloads through the repository and runs once more from the clock check.
- The `Version` lives on each `DailyMenuEntry` (per dish) and each `PickupSlot`, not on the whole menu, so orders for different dishes do not block each other unnecessarily.
- `Order` has its own `Version` (Sprint 3 review, finding 1): two transitions of one order that both read it as `Placed` (a cancel and a pickup on the menu date before 10:00, or a pickup and a no-show after the window) cannot both save. The second gets `Concurrency.Conflict` (409), so an order is never `PickedUp` while its portions went back to stock (R8).
- `Wallet` has its own `Version` (D66, R33): a charge only adds a `WalletEntries` row, so `EfWalletRepository.UpdateAsync` marks the wallet's row changed (as `EfOrderRepository` does for an order whose lines changed) and every save checks and renews the token. Two orders of one student that both read the last money cannot both save; the loser is retried once and refused `Wallet.InsufficientFunds`. `WalletLoadTests` races ten orders for money for three, five runs on each setup of §9.3. The counter's top-up and payout take the same token, so a top-up or payout that races an order is retried once too (R34). `EfWalletRepository` reads the ledger oldest first (by time, then id), as `Wallet.Entries` promises.
- `MenuItem` has **no** `Version`: two edits of the same dish at the same time are last-write-wins. Only a dish deleted, or its name taken, by another request since it was read is a `Concurrency.Conflict` (unit of work, SQLite error 19 or 0 rows affected). The repository interfaces' docs say exactly this.
- R3 (window capacity) is enforced with the same mechanism: a `Booked` counter with a concurrency token, not a `COUNT(*)` query. A count query has a race window and can overshoot by one under load.
- Since Sprint 2 the repositories are EF Core + SQLite, one `DbContext` per request. They never save; `EfUnitOfWork` saves once per command and turns a lost race into `Concurrency.Conflict` (409): a stale `Version` (`DbUpdateConcurrencyException`), or a unique index or foreign key refusing the write (SQLite error 19).
- The database enforces the rules a race could slip past: a unique index on `DailyMenus.Date` (R9), a unique `NOCASE` index on `MenuItems.Name` (R12; `MenuItems.Allergens` holds a dish's allergens as one integer of flags, R22, so the `Allergens` values are fixed in the enum and never renumbered), `DailyMenuEntries.MenuItemId` → `MenuItems` with `Restrict` (R13), a unique `NOCASE` index on `Accounts.Email` (R15) and on `PendingRegistrations.Email` (one sign-up per email, R24; its `Version` token stops two wrong codes sent at once from both saving a stale attempt count, D53), a unique index on `PendingPasswordResets.AccountId` (one reset per account, R25, D58; `AccountId` → `Accounts` with cascade delete, and a `Version` token for the same reason), `Accounts.SecurityStamp` (R26: required, the database default an empty text only for the rows older than the column, whose stamp then matches a new sign-in until the first password change), and a unique index on `Orders (StudentId, MenuDate)` filtered to orders that are not `Cancelled` (R11; `OrderStatus` is stored as a number, so its values are fixed in the enum), and a unique index on `Carts (StudentId, MenuDate)` (R28: one cart per student and day; the table has no `Version`, the last save wins, and its lines are one JSON column, `Lines`, since they are only read and written with their cart, D60; `Carts.StudentId` → `Accounts` with cascade delete), and a unique index on `DishRatings (OrderId, MenuItemId)` (R31: one rating per dish of an order; no `Version`, the last rating wins, and two first ratings of a dish at once are a `Concurrency.Conflict` that `RateOrderDishes` retries once, D65; `DishRatings.OrderId` → `Orders` with cascade delete, and an index on `MenuItemId` for the period report; no foreign key to the dish, as an order line has none), a unique index on `Wallets.StudentId` (one wallet per student, R33; no foreign key to the account, as orders have none, so the ledger outlives a deleted account, D68) and on `WalletEntries.Reference` (the same money move never written twice; `WalletEntries.WalletId` → `Wallets` with cascade delete, an index on `OrderId`; `Amount` is a signed decimal, stored as text as `MenuItems.Price` is), with `Orders.Payment` a number (`AtCounter` = 0, the default for the rows older than the column) and `OrderLines.UnitPrice` a decimal (R32). A menu's entries and slots use a **required** foreign key with cascade delete, so a child removed from the menu is deleted, never left behind with an empty key.
- Every key is `ValueGeneratedNever()` (D21): ids come from the domain, and a new child added to a loaded menu is inserted, not sent as an `UPDATE`. `DateTime` values are read back as UTC.
- `DailyMenu.Update` changes every dish and slot that stays **in place** (same instance, same id, same reservations), adds new ones and drops the ones left out. EF Core therefore keeps tracking the instances it loaded: it sees modified rows, inserts and orphans to delete, never a second instance with the same key. The update validates everything first (`CanChangeTotal`, `CanChange`) and only then applies it, so it stays all-or-nothing.
- **Schema migrations (D23, since Sprint 5):** `Persistence/Migrations` in `CampusCanteen.Infrastructure` holds the EF Core migrations; `MigrateDatabase()` applies them at startup. A model change ships with its migration, which only M1 creates:

  ```bash
  dotnet tool restore
  dotnet ef migrations add <Name> --project src/CampusCanteen.Infrastructure --startup-project src/CampusCanteen.Api --output-dir Persistence/Migrations
  ```

  Without it, `Migrate()` refuses the pending model change, so the API and every integration test fail. A migration that alters a column is checked for SQLite's limits (a table rebuild) before it is merged.
- SQLite serialises writers. The running API uses a file database (`canteen.db` in the API project folder, gitignored) in SQLite's default journal mode, with **connection pooling off** (D29): every `DbContext` gets its own connection, opened and closed for real. A write that finds the database locked is retried by Microsoft.Data.Sqlite for up to 30 s (the command timeout), so parallel requests wait instead of failing. WAL mode was tried and dropped (D29). Integration tests use in-memory SQLite; the load test uses one connection per request (§9.3).

## 9.3 How we prove it

1. **Deterministic tests** (`tests/CampusCanteen.Api.IntegrationTests/Persistence/EfUnitOfWorkConcurrencyTests.cs`, done): two `DbContext`s load the same menu before either saves. When both reserve the last portion, or book the last slot place, the first save wins and the second returns `Concurrency.Conflict`; `PortionsLeft` stays 0 and `Booked` stays at capacity. After the conflict, `Reset()` and a fresh read see the portion gone, so the retry (D1) gets `DailyMenu.SoldOut`. A cancel and a pickup of one order, read by both before either saves, end the same way: the second save returns `Concurrency.Conflict` and the order keeps the first status. None of it depends on timing.
2. **Load test** (`Features/Orders/PlaceOrder/PlaceOrderLoadTests.cs`, done): 5 portions, 20 students order at once through `WebApplicationFactory<Program>`, each request on its own connection (`ParallelCanteenApiFactory`). Every response is a 201 or a 409 (`DailyMenu.SoldOut` or `Concurrency.Conflict`), and the database holds exactly one order, one reserved portion and one slot booking per 201. It runs 20 times on a file database in SQLite's default journal mode, as `canteen.db` runs, and 20 times on a shared-cache in-memory database.
   - **What it asserts, and why not "exactly *k* × 201":** with one retry (D1), a burst can leave a student with `409 Concurrency.Conflict` after losing twice, so "every portion is sold" is not guaranteed by design. The test asserts what *is* guaranteed: never more than *k* sold, `PortionsLeft = k − sold`, never negative. In practice every one of over 300 runs sold exactly 5; up to 5 students per run lost twice.
   - **What it found:** under parallel load the API now and then answered with a **500** (3 of 13 full test runs failed this way, a handful of requests among thousands): `SQLite Error 5` (`unable to delete/modify collation sequence due to active statements`, or `database is locked`) while Microsoft.Data.Sqlite reset a **pooled** connection on its way back to the pool. The data was never wrong (the 500 came before any save), but a 500 is not an acceptable answer. Fix: connection pooling is off for every SQLite connection (`UseCanteenSqlite`, D29). After it, 15 full test runs (600 load runs) had no 500.
3. **Live Postman demo** (done): [`postman/HardRuleDemo.postman_collection.json`](../../postman/HardRuleDemo.postman_collection.json), run by [`postman/run-hard-rule-demo.ps1`](../../postman/run-hard-rule-demo.ps1). Its setup creates a SYNTHETIC dish, a one-portion menu and two students. The runner starts two Newman processes with separate student sign-ins and cookie jars; a temporary loopback barrier waits until both signed-in clients are ready to send their order before releasing them. It verifies their request intervals overlap, exactly one returns 201 and the other 409 (`DailyMenu.SoldOut` or `Concurrency.Conflict`), and the menu has `portionsLeft: 0`.
