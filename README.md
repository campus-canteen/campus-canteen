# CampusCanteen

> Lunch pre-orders for the campus canteen. Students pick lunch in the morning and collect it in a fixed 15-minute window; the kitchen gets a **demand forecast** (ML.NET, SSA time series) for the next working days.

![.NET 11](https://img.shields.io/badge/.NET-11-512BD4) ![EF Core + SQLite](https://img.shields.io/badge/EF%20Core-SQLite-003B57) ![ML.NET](https://img.shields.io/badge/ML.NET-TimeSeries%20(SSA)-blue) ![Team](https://img.shields.io/badge/team-5%20people-success) ![Status](https://img.shields.io/badge/status-in%20development-yellow)

**Stack:** .NET 11 minimal APIs · vertical slices · hand-written CQRS handlers · Repository + Unit of Work · EF Core with SQLite · `Result<T>` for expected errors · `TimeProvider` for every clock-dependent rule · xUnit + FluentAssertions 7.* with hand-written fakes · coverlet + ReportGenerator · Postman collections for API tests · ML.NET (`Microsoft.ML.TimeSeries`, `ForecastBySsa`) · code generated from our own Claude skills (`.claude/skills/`).

**Shape:** 3 aggregates · 9 business slices + 1 AI slice (from the brief) · 8 CRUD slices (from Sprint 1) · 1 hard concurrency rule.

> **Sources of truth.** Two documents are **binding** and are not ours to change: the project brief (*"5 new projects with an AI module"*, F. Olariu, Oct 2026, project 3 CampusCanteen) and the teacher's **sprint assignments for Sprints 0, 1 and 2** (summarised in [§12](#12-sprint-plan)). From Sprint 3 the team plans its own sprints. This README is our plan: it can change at any time, but it must always comply with those documents. When they disagree with this README, the README is wrong and gets fixed in the same week.

---

## Table of contents

1. [The problem in one paragraph](#1-the-problem-in-one-paragraph)
2. [Team and responsibilities](#2-team-and-responsibilities)
3. [Scope](#3-scope)
4. [Domain model](#4-domain-model)
5. [Business rules catalogue](#5-business-rules-catalogue)
6. [Use cases](#6-use-cases)
7. [API surface](#7-api-surface)
8. [Architecture](#8-architecture)
9. [The hard rule: stock never goes negative](#9-the-hard-rule-stock-never-goes-negative)
10. [AI module: GetDemandForecast](#10-ai-module-getdemandforecast)
11. [Testing strategy](#11-testing-strategy)
12. [Sprint plan](#12-sprint-plan)
13. [How we work](#13-how-we-work)
14. [Risks](#14-risks)
15. [Decisions](#15-decisions)
16. [Verify before building](#16-verify-before-building)
17. [Getting started](#17-getting-started)
18. [Final deliverables checklist](#18-final-deliverables-checklist)

---

## 1. The problem in one paragraph

Every day the canteen cooks too much of one dish and runs out of another, and students queue for 30 minutes at 13:00. **CampusCanteen** lets a student pre-order lunch from the day's menu until **10:00**, choose a **15-minute pickup window**, and collect a ready tray. Portion stock is enforced in real time, so two students can never get the last portion of the same dish. On the kitchen side, the manager sees a daily report and a **forecast of portions for the next 5 working days**, which helps decide how many portions to put on tomorrow's menu. The forecast is only a suggestion: it never changes stock on its own.

---

## 2. Team and responsibilities

18 slices in total: the 10 from the brief (9 business + 1 AI) and the 8 extra CRUD slices required by Sprint 1. Every member owns their slices **end to end** (endpoint, handler, domain rules, tests, Postman requests), plus **one cross-cutting area** and **one Claude skill** (Sprint 2). `M1`…`M5` are used as short names everywhere else in this README.

| Member | Role | Brief slices | CRUD slices (Sprint 1) | Cross-cutting ownership | Claude skill | Reviews PRs of |
| --- | --- | --- | --- | --- | --- | --- |
| **M1** · Iacob David-Gabriel (`@IntCommandNew`) | Tech lead & integrator | `CreateMenuItem`, `GetMyOrders` | `UpdateMenuItem`, `DeleteMenuItem` | Solution skeleton, `Result<T>`/`Error`, CQRS interfaces, Repository + UoW, `DbContext` & **migrations**, CI, releases | `efcore-sqlite-repositories` | M3 |
| **M2** · Bîlu Melora-Cristiana (`@melora28`) | Menu owner | `PublishDailyMenu`, `GetDailyMenu` | `UpdateDailyMenu`, `DeleteDailyMenu` | `DailyMenu` aggregate, portion stock, **pickup slots** & capacity, working-day calendar | `cqrs` | M4 |
| **M3** · Maftei Teodora (`@iLikeTortelini`) | Ordering & concurrency owner | `PlaceOrder`, `CancelOrder` | `GetDailyMenuById`, `GetDailyMenus` | `Order` aggregate, concurrency-token configuration, **hard-rule tests**, conflict → 409 mapping | `unit-testing` | M1 |
| **M4** · Isari Andrew (`@andrewisari`) | Fulfilment & reporting owner | `MarkPickedUp`, `MarkNoShow`, `GetDailyReport` | – | Order state machine transitions, read-side projections, **Postman collection** & Newman in CI | `integration-testing` | M5 |
| **M5** · Georgică Dănuț-Liviu (`@DanutGeorgica`) | AI/ML owner | `GetDemandForecast` | `GetMenuItemById`, `GetMenuItems` | `IDemandForecaster` port + fakes, **Seed / Evaluate** tools, evaluation section of this README | `code-review` | M2 |

Rules of thumb:

- **Review ring:** M1 ↔ M3, M2 → M4 → M5 → M2. Everyone reviews exactly one person and is reviewed by exactly one person.
- **Bus factor 2:** the reviewer of a slice must be able to take it over if the owner is unavailable.
- **M1 owns migrations:** nobody else adds a migration; you open an issue with the model change and M1 generates it. This avoids the classic five-people-five-migrations merge conflict.
- **M5 does not wait for real data:** the synthetic seed lets the AI stream run in parallel with the business slices.

---

## 3. Scope

### In scope

- The 3 aggregates (`MenuItem`, `DailyMenu`, `Order`), the 9 business slices and the AI slice from the brief.
- Full CRUD on two resources, **MenuItems** and **DailyMenus** (Sprint 1): `CreateMenuItem` and `PublishDailyMenu` play the *Create* role, plus 8 slices for get-by-id, list, update and delete.
- Time rules driven by `TimeProvider` (order cutoff, pickup windows, no-show).
- The hard concurrency rule with a `Version` concurrency token and **409 Conflict**.
- Two console tools: **Seed** (SYNTHETIC history) and **Evaluate** (model vs baseline). There is no Train tool: the API fits SSA on the current data at every request (D36).
- Unit, handler and integration tests with coverage reports; a Postman collection covering happy paths and every rule violation.
- Five Claude skills, `PROMPTS.md` and `REVIEW.md` (Sprint 2).
- Dish descriptions and allergens: a short description and the EU's 14 allergens per dish, set by the manager and shown to students (Sprint 6, D49).
- Accounts and sign-in for four roles (student, canteen manager, counter staff, administrator); only students register; the administrator is seeded, signs in with a password and a TOTP code, and manages the canteen staff accounts (Sprint 5, D42).
- Student sign-up with a university email only (`@info.uaic.ro`, configurable) and a 6-digit code sent to it: the account is added only once the code is verified; existing accounts are unchanged (Sprint 6, D53).
- Passwords changed by their owner (every role) and a forgotten student password reset by a 6-digit code emailed to the student; the administrator resets a staff password; a changed password ends every other session (Sprint 7, D58). The sign-up code and the reset code are the only emails the API sends, each in the page's language.
- The web UI in Romanian, English and French, with each language's formats for dates, numbers and RON; what people typed (dish names, descriptions, names) is shown as typed (Sprint 7, D57).
- Payments (Sprint 8, D66, D67): each order is paid from the student's prepaid wallet, charged when placed, or in cash at the counter on pickup. The wallet is an append-only ledger that never goes below zero, topped up in cash at the counter or by card through Stripe's test mode (test cards only, no real money). A cancel refunds the charge; a no-show keeps it.
- A profile for every role and the student's own data (Sprint 8, D68): the display name, the preferred language for every email, the student's hidden allergens kept on the account, a download of everything stored about the student, and deleting one's own account, which anonymises the student's records instead of removing them.
- A web UI (`frontend/`, Angular, from Sprint 4, D30), for phones from 360 px and desktops from Sprint 5 (D43), over the same API: a student area (menus, cart, pickup window, my orders, cancel, a QR code on each order still to collect) and a manager area (dishes, publish a menu, the demand forecast, daily report), the counter staff's page (today's orders, picked up, no-show, a ticket's QR code read with the camera, D64) and the administrator's staff accounts. It adds no rule of its own: every rule stays in the API ([§8.5](#85-frontend-sprint-4-d30)).

### Out of scope (explicitly, to protect the deadline)

- Notifications and nutrition data (allergens came into scope in Sprint 6, D49; payments in Sprint 8, D66). The API sends three emails only: the sign-up code (D53), the password-reset code (D58) and the confirmation of a placed order (D63); no reminders, and nothing on a change, a cancel or the counter's marks.
- Multiple canteens. There is one canteen with one menu per day.

---

## 4. Domain model

```mermaid
classDiagram
    direction LR

    class MenuItem {
        +Guid Id
        +string Name
        +string Category
        +Price Price
        +bool IsActive
        +string Description
        +Allergens Allergens
        +Create(name, category, price, isActive, description, allergens)$ Result~MenuItem~
        +Update(name, category, price, description, allergens) Result
        +SetActive(isActive)
    }

    class Allergens {
        <<flags enumeration>>
        Gluten
        Crustaceans
        Eggs
        Fish
        Peanuts
        Soybeans
        Milk
        Nuts
        Celery
        Mustard
        Sesame
        Sulphites
        Lupin
        Molluscs
    }

    class Price {
        <<value object>>
        +decimal Amount
    }

    class DailyMenu {
        +Guid Id
        +DateOnly Date
        +IReadOnlyList~DailyMenuEntry~ Entries
        +IReadOnlyList~PickupSlot~ Slots
        +bool HasOrders
        +Publish(date, entries, slots, today) Result~DailyMenu~$
        +Update(entries, slots) Result
        +ReservePortions(menuItemId, qty) Result
        +ReleasePortions(menuItemId, qty) Result
        +BookSlot(start) Result
        +ReleaseSlot(start) Result
    }

    class DailyMenuEntry {
        +Guid Id
        +Guid MenuItemId
        +int PortionsTotal
        +int PortionsLeft
    }

    class PickupSlot {
        +Guid Id
        +PickupWindow Window
        +int Capacity
        +int Booked
    }

    class PickupWindow {
        <<value object>>
        +TimeOnly Start
        +TimeOnly End
    }

    class Order {
        +Guid Id
        +Guid StudentId
        +DateOnly MenuDate
        +PickupWindow Pickup
        +OrderStatus Status
        +DateTime PlacedAtUtc
        +OrderPayment Payment
        +decimal Total
        +IReadOnlyList~OrderLine~ Lines
        +Place(NewOrder input)$ Result~Order~
        +ParsePayment(value)$ Result~OrderPayment~
        +TotalAfter(lines) decimal
        +Cancel(nowUtc, cutoffUtc) Result
        +MarkPickedUp(todayLocal) Result
        +MarkNoShow(nowUtc, pickupEndUtc) Result
        +UndoMark(todayLocal) Result
    }

    class OrderLine {
        +Guid Id
        +Guid MenuItemId
        +int Quantity
        +decimal UnitPrice
    }

    class OrderPayment {
        <<enumeration>>
        AtCounter
        Wallet
    }

    class Wallet {
        +Guid Id
        +Guid StudentId
        +decimal Balance
        +IReadOnlyList~WalletEntry~ Entries
        +Open(studentId)$ Wallet
        +CanCharge(amount) Result
        +Charge(orderId, amount, nowUtc) Result
        +Refund(orderId, amount, nowUtc) Result
        +RefundAll(orderId, nowUtc)
        +TopUp(amount, reference, byAccountId, nowUtc) Result
        +PayOut(byAccountId, nowUtc) Result
        +ChargedFor(orderId) decimal
    }

    class WalletEntry {
        +Guid Id
        +WalletEntryKind Kind
        +decimal Amount
        +string Reference
        +DateTime CreatedAtUtc
        +Guid? OrderId
        +Guid? ByAccountId
    }

    class OrderStatus {
        <<enumeration>>
        Placed
        Cancelled
        PickedUp
        NoShow
    }

    MenuItem *-- Price
    MenuItem --> Allergens
    DailyMenu "1" *-- "1..*" DailyMenuEntry : entries
    DailyMenu "1" *-- "1..*" PickupSlot : slots
    PickupSlot *-- PickupWindow
    Order "1" *-- "1..*" OrderLine : lines
    Order *-- PickupWindow
    Order --> OrderStatus
    Order --> OrderPayment
    Wallet "1" *-- "*" WalletEntry : entries
    WalletEntry "*" ..> "0..1" Order : OrderId
    DailyMenuEntry "*" --> "1" MenuItem : MenuItemId
    OrderLine "*" --> "1" MenuItem : MenuItemId
    Order ..> DailyMenu : MenuDate
```

### Relationships (Sprint 1 requirement)

| Kind | Where |
| --- | --- |
| **One-to-many** | `DailyMenu` → `PickupSlot`; `Order` → `OrderLine`; `Order` → `DishRating` (by the order's id, a separate aggregate, D65); `Wallet` → `WalletEntry` (D66) |
| **Many-to-many through a join entity** | `DailyMenu` ↔ `MenuItem` through **`DailyMenuEntry`** (a menu has many dishes, a dish is on many menus; the join entity carries the portion stock). `Order` ↔ `MenuItem` through `OrderLine` works the same way. |
| **Value objects** (immutable `record`) | `Price` (amount > 0), `PickupWindow` (start < end) |

Modelling rules, from Sprint 1: every entity has a `Guid Id`, created by its own factory with `Guid.CreateVersion7()` (time-ordered; no id is accepted from outside the domain, D21); value objects are `record`s; state is validated inside factory methods and methods, which return a `Result` instead of throwing; setters are `private set`; collections are exposed only as `IReadOnlyList<T>`; the domain does not reference ASP.NET or EF Core.

Child entities (`DailyMenuEntry`, `PickupSlot`, `OrderLine`) have no public constructor: the root creates them from plain input records (`NewMenuEntry`, `NewPickupSlot`, `NewOrderLine`), so an invalid child can never exist. `DailyMenu.Update` is all-or-nothing and keeps the id and reservations of every dish and slot that stays on the menu. Methods stay at a cyclomatic complexity of 10 or less (D22): creating the children goes through one helper, `ResultList.CreateAll`, and `Update` is split into small steps (validate, plan entries, plan slots, apply).

Domain methods never read configuration or the clock. The handler builds the instants it needs (`cutoffUtc`, `pickupEndUtc`, `todayLocal`) from `appsettings.json` and `TimeProvider` and passes them in. The concurrency token (`Version`) is **not part of the domain** at all; EF Core manages it (see [§9.2](#92-design-notes-for-sqlite)).

### Aggregates and their boundaries

| Aggregate | Root | Children | Invariants it protects |
| --- | --- | --- | --- |
| `MenuItem` | `MenuItem` | – (`Price` value object, `Allergens` flags) | name required, price > 0 (R12), description at most 300 characters (R21), allergens only from the EU's 14 (R22) |
| `DailyMenu` | `DailyMenu` | `DailyMenuEntry`, `PickupSlot` | one menu per date, a dish appears once per menu, `PortionsLeft` in `[0, PortionsTotal]`, `Booked` in `[0, Capacity]` |
| `Order` | `Order` | `OrderLine` | at least one line, quantity ≥ 1, explicit state machine; each line keeps its price, the payment method never changes (R32) |
| `Wallet` | `Wallet` | `WalletEntry` | one per student; entries only added; the balance is their sum and never below zero; a refund never more than the order's charge; a reference never used twice (R33, D66) |
| `DishRating` | `DishRating` | – | one per order and dish, only on a picked-up order of its student, only within 7 days of its day (R31, D65); it refers to its order by id and never changes it |

Cross-aggregate rules (unique menu-item name, "a dish on a menu must exist and be active", "an item on a menu cannot be deleted", the cutoff lock) need data from more than one aggregate or the clock, so they are checked in the **handler**, never in the endpoint.

> **Conscious trade-off:** `PlaceOrder` changes two aggregates in one transaction (it creates an `Order` and reserves portions and a slot on `DailyMenu`; since D66 a `Wallet` order also charges the `Wallet`, a third). Strict DDD says one aggregate per transaction; we accept the Unit of Work spanning both because the stock rule must be atomic and SQLite gives us a cheap local transaction.

### Order state machine

```mermaid
stateDiagram-v2
    [*] --> Placed : PlaceOrder before cutoff
    Placed --> Cancelled : CancelOrder before cutoff, portions and slot released
    Placed --> PickedUp : MarkPickedUp on the menu date
    Placed --> NoShow : MarkNoShow after the pickup window ended
    Cancelled --> [*]
    PickedUp --> [*]
    NoShow --> [*]
    PickedUp --> Placed : UndoOrderMark on the menu date
    NoShow --> Placed : UndoOrderMark on the menu date
```

Any other transition (for example `PickedUp → Cancelled`, `NoShow → PickedUp`, or undoing a mark on another day) returns `Error.Conflict("Order.InvalidTransition")` or `Error.BusinessRule("Order.NotOnMenuDate")`. **It never throws.**

---

## 5. Business rules catalogue

Every rule has an ID. Issues and PRs refer to these IDs, and tests carry them as a trait: `[Trait("Rule", "R1")]` (test naming is in [§11](#11-testing-strategy)).

> The thresholds (10:00, 15 minutes, N = 20) are design proposals from the brief and from us, not fixed requirements. They live in `appsettings.json`, never as magic numbers in code.

| ID | Rule | Enforced in | Error → HTTP |
| --- | --- | --- | --- |
| **R1** | Orders for date *D* close at **10:00 local time** (Europe/Bucharest) on *D*. Ordering for a future date with a published menu is allowed (D11). | `PlaceOrder` handler (cutoff built from config + `TimeProvider`) | `Order.OrdersClosed` → 422 |
| **R2** | Cancelling is allowed only while the order is `Placed` and before the cutoff of R1. | `Order.Cancel` + `CancelOrder` handler | `Order.CancelWindowClosed` → 422 |
| **R3** | Each **15-minute pickup window** accepts at most **N** orders (default N = 20). The chosen window must be one of the menu's slots. | `PickupSlot` (counter + concurrency token) | `PickupSlot.Full` → 409, `PickupSlot.NotFound` → 422 |
| **R4** | ⚠️ **HARD RULE:** portion stock can **never** go negative. Every ordered dish must be on that day's menu. | `DailyMenuEntry` + concurrency token | `DailyMenu.SoldOut` → 409, `DailyMenu.ItemNotOnMenu` → 422 |
| **R5** | Two concurrent writes on the same menu entry or slot: exactly one wins, the other gets **409**; `PlaceOrder` retries once after resetting tracked state. | EF Core concurrency token (`Version`, set automatically, [§9](#9-the-hard-rule-stock-never-goes-negative)) | `Concurrency.Conflict` → 409 |
| **R6** | An order not collected is marked `NoShow`, and only **after its pickup window has ended**. | `Order.MarkNoShow` + `MarkNoShow` handler | `Order.TooEarlyForNoShow` → 422 |
| **R7** | `MarkPickedUp` is allowed only on the menu date and only for `Placed` orders. | `Order.MarkPickedUp` + `MarkPickedUp` handler | not `Placed`: `Order.InvalidTransition` → 409; wrong day: `Order.NotOnMenuDate` → 422 |
| **R8** | Cancelling returns portions and the slot place; `NoShow` does **not** return portions (the food was cooked). | `CancelOrder` handler and `DailyMenu.ReleasePortions`/`ReleaseSlot` | – |
| **R9** | A menu can be published once per date, only for today or a future date, with stock > 0 for each dish and only active menu items. | `DailyMenu.Publish`; dishes exist and are active: `PublishDailyMenu` / `UpdateDailyMenu` handlers; one menu per date: the repository (unique date, like a unique index) | `DailyMenu.AlreadyPublished` → 409, `DailyMenu.UnknownMenuItem` → 422, `MenuItem.Inactive` → 422, validation → 400 |
| **R10** | `GetDemandForecast` is a **suggestion** and never changes stock or menus. `GetForecastAccuracy` evaluates past predictions without changing business state or writing forecast-log telemetry. | `GetDemandForecast` and `GetForecastAccuracy` are queries | – |
| **R11** | A student has at most **one active** (not `Cancelled`) order per menu date (D4, always on). | `PlaceOrder` handler + unique partial index `(StudentId, MenuDate) WHERE Status <> 'Cancelled'` | `Order.AlreadyExists` → 409 |
| **R12** | A menu item has a non-empty name, unique (case-insensitive), and a price > 0. | `MenuItem` / `Price` + `CreateMenuItem`, `UpdateMenuItem` handlers | `MenuItem.DuplicateName` → 409, validation → 400 |
| **R13** | A menu item that appears on any daily menu cannot be deleted; it can only be deactivated (`UpdateMenuItem` with `isActive = false`). | `DeleteMenuItem` handler | `MenuItem.InUse` → 409 |
| **R14** | A daily menu can be updated or deleted only before the cutoff of its date. Once it has orders: `PortionsTotal` cannot drop below the portions already reserved, slot `Capacity` cannot drop below `Booked`, a dish or slot that has orders cannot be removed, and the menu cannot be deleted. | `DailyMenu.Update` (below ordered, removing ordered) + `UpdateDailyMenu`, `DeleteDailyMenu` handlers (cutoff lock via `CanteenClock.IsPastCutoff`, menu with orders via `DailyMenu.HasOrders`) | `DailyMenu.Locked` → 422, `DailyMenu.BelowReserved` → 422, `DailyMenu.InUse` → 409 |
| **R15** | One account per email: emails are stored trimmed and lower case and compared case-insensitively. An account has a valid email, a name (≤ 100 characters) and a password of 8 to 128 characters, kept only as a salted hash (D42). | `Account.CanCreate` / `Account.Create` + `SendRegistrationCode` and `VerifyRegistration` handlers (email taken) + unique `NOCASE` index on `Accounts.Email` | `Account.EmailTaken` → 409, validation → 400 |
| **R16** | Each route serves only its roles (D42, §7 *Who may call it*): a student places, changes, cancels and reads only their own orders and keeps only their own carts (D60), the student being the signed-in account and never a value in the request; the manager runs dishes, menus, the forecast and the reports; counter staff read a day's orders and mark pickups and no-shows, and pay money into and out of a student's wallet (R34); a student reads only their own wallet (D66), and reads, exports and deletes only their own data and account (D68); every role reads and changes only its own profile (D68) and tops up only it by card (R35); every signed-in role reads dishes and menus; registering (and, since D53, asking for and verifying a sign-up code), signing in and out, the canteen settings and Stripe's webhook (which lets in only what Stripe signed, R35) are open. | route policies (`Policies`, the route groups in `Program.cs`) + `CancelOrder` and `UpdateOrder` handlers (another student's order) + `GetCart` and `SaveCart` (the cart of the signed-in student only) | `Auth.SignInRequired` → 401, `Auth.Forbidden` → 403, `Order.NotFound` → 404 |
| **R17** | The administrator signs in with a password **and** the 6-digit code of an authenticator app (TOTP, RFC 6238: HMAC-SHA1, 30-second steps, one step of drift either way). Only an administrator has a TOTP secret (base32, at least 160 bits); other roles ignore any code they send (D42, ADR-042 *Administrator*). | `Account.Create` (the secret) + `SignIn` handler + `TotpCodes` | `Account.CodeRequired` → 401 (right password, missing or wrong code), `Account.TotpSecretInvalid` / `Account.TotpSecretNotAllowed` stop the seed at startup |
| **R18** | The administrator manages the canteen staff (manager and counter staff): creates their accounts, moves them between the two staff roles, deactivates and reactivates them. Since D68 the administrator also lists the students (searched by name or email, 20 a page) and deactivates and reactivates a student; a deactivated student's orders stay as they are. On the staff routes students and administrators are out of reach, and on the student routes staff and administrators (as if they did not exist). A deactivated account cannot sign in, and an open session of an account that was deactivated, changed role or, since D58, changed password (R26) ends at its next request. | `Account.ParseStaffRole` / `Account.ChangeStaff` / `Account.SetStudentActive` + the staff and student handlers + `SignIn` handler + `SessionCheck` (the cookie checked against the stored account on every request, its security stamp included) | `Account.RoleNotStaff`, `Account.IsActiveRequired`, `Account.InvalidPage` → 400, `Account.NotFound` → 404, `Account.InvalidCredentials` → 401 (deactivated), `Auth.SignInRequired` → 401 (session ended) |
| **R19** | A student refused because a dish is sold out (`DailyMenu.SoldOut`) is recorded as demand turned away: once per student, dish and menu date, with the portions asked for; a retry adds nothing. A student who gets the dish later that day is not counted. Changing an order (R20) records only the extra portions asked for. Recording never changes the answer (still 409) and is written outside the order's unit of work, so it cannot touch stock (D47). | `PlaceOrder` and `UpdateOrder` handlers + `ISoldOutLog` (`EfSoldOutLog`, the `SoldOutRefusals` table) + `DemandQueries.TurnedAway` | – (the refusal stays `DailyMenu.SoldOut` → 409) |
| **R20** | A student changes their own order (its dishes, their quantities and its pickup window; never its date) only while it is `Placed` and before the cutoff of R1, the same moment as cancelling (R2). The body is the full new list of dishes. Only what changes is checked and moved: a dish whose portions grow must exist and be active, the menu reserves what grows (R4) and releases what shrinks, and the booking moves to the new window (R3). A dish kept keeps its order line. An unchanged order is returned as it is and nothing is saved. One save under the order's `Version`, so two changes of one order cannot both save; a lost race is retried once (R5, D1). | `Order.CanChange`, `Order.CanBeChanged`, `Order.Change` + `UpdateOrder` handler | `Order.OrdersClosed` → 422, `Order.InvalidTransition` → 409 |
| **R21** | A dish's description is optional, stored trimmed (none is an empty text) and at most **300 characters** after trimming (D49). | `MenuItem.Create` / `MenuItem.Update` | `MenuItem.DescriptionTooLong` → 400 |
| **R22** | A dish's allergens come only from the EU's fixed list of 14 (Regulation (EU) No 1169/2011, Annex II: `Gluten`, `Crustaceans`, `Eggs`, `Fish`, `Peanuts`, `Soybeans`, `Milk`, `Nuts`, `Celery`, `Mustard`, `Sesame`, `Sulphites`, `Lupin`, `Molluscs`), named in any case; a name given twice counts once, and they are always returned in the list's order. None entered is an empty list, which means "none listed", never "none in it" (D49). | `AllergenList.Parse` + `MenuItem.Create` / `MenuItem.Update` (only the list's flags) | `MenuItem.UnknownAllergen` → 400 |
| **R23** | A student signs up only with a university email: its domain, the part after the `@`, is one of `Accounts:StudentEmailDomains` (default `info.uaic.ro`), ignoring case; a subdomain is another domain. Only sign-up asks this: existing accounts, sign-in and the staff accounts the administrator makes are unchanged (D53). | `Account.CheckStudentDomain` + `SendRegistrationCode` handler | `Account.EmailDomainNotAllowed` → 400 |
| **R24** | A student account is added only after the 6-digit code emailed to its address is verified (D53). Asking for a code keeps a pending registration (the password and the code only as hashes) and sends the code before anything is saved; asking again for the same email sends a new code, replacing the name, password and old code, but not within **60 s** of the last one. A code lasts **15 minutes**; **5** wrong codes void it until a new one is asked for (each wrong one is counted and saved). A verified code makes the student, removes the pending registration and does not sign in. The times and the attempts are `Accounts:Verification` settings. | `PendingRegistration` (`Start`, `CanRenew`, `Renew`, `Verify`, `ToAccount`) + `SendRegistrationCode` and `VerifyRegistration` handlers + `IEmailSender` + the `PendingRegistrations` table (unique `NOCASE` email, `Version` token) | `Account.CodeResendTooSoon` → 429, `Account.RegistrationNotFound` → 404, `Account.CodeExpired`, `Account.CodeWrong`, `Account.CodeAttemptsExceeded` → 422, `Email.SendFailed` → 503 |
| **R25** | **A student who forgot the password resets it with a 6-digit code emailed to them** (D58), by R24's rules: a code lasts **15 minutes**, a new one is sent only **60 s** after the last, **5** wrong codes void it (each wrong one counted and saved). Asking for a code answers the same **202 with no body** for every email of the right shape, so the API never says whether an email has an account: only a student gets a code (staff and administrator passwords are the administrator's, R26, or configuration's); within the 60 s nothing is sent; the code is emailed **before** the reset is saved, and a code that could not be sent is not saved (the sender logs why). Resetting checks the email's shape and the new password (R15) first; then an unknown email, an account that is not a student and an account with no reset waiting all answer `Account.CodeWrong`, as a wrong code does. A right code sets the new password (a new security stamp, so every session of the account ends, R26) and removes the pending reset in one save; it does not sign in. The time a request about a real student takes (a hash, an email) can differ from an unknown email's: accepted. The email is in the page's language (D57) and says the password does not change without the code. | `Account.CheckEmail`, `PendingPasswordReset` (`Start`, `CanRenew`, `Renew`, `Verify`) + `SendPasswordResetCode` and `ResetPassword` handlers + `IEmailSender` + the `PendingPasswordResets` table (unique account, `Version` token) | `Account.EmailRequired`, `Account.EmailInvalid`, `Account.PasswordTooShort`, `Account.PasswordTooLong` → 400, `Account.CodeExpired`, `Account.CodeWrong`, `Account.CodeAttemptsExceeded` → 422 |
| **R26** | **Every account changes its own password**, giving the current one first; the new one follows R15 (D58). The administrator gives a staff account a new password, within R18's reach (a student or an administrator is not found). Any password change gives the account a new **security stamp**, a random value the sign-in cookie carries: every session issued before it ends at its next request (R18's check), and the session that changed its own password gets a new cookie and stays signed in. The administrator's TOTP secret never changes with the password. | `Account.CheckPassword`, `Account.SetPassword`, `Account.ResetStaffPassword` + `ChangePassword` and `ResetStaffPassword` handlers + `SessionCheck` + the `Accounts.SecurityStamp` column | `Account.PasswordTooShort`, `Account.PasswordTooLong` → 400, `Account.CurrentPasswordWrong` → 422, `Account.NotFound` → 404 (not staff), `Auth.SignInRequired` → 401 (session ended) |
| **R27** | Counter staff can undo a `PickedUp` or `NoShow` mark back to `Placed` only on the order's menu date by the canteen clock (`TimeProvider`), at any time that day (D59). Nothing else moves (no stock, no booking, no log), and the order can be marked again as usual (`MarkPickedUp` at once, `MarkNoShow` after its window). | `Order.UndoMark` + `UndoOrderMark` handler | `Order.InvalidTransition` → 409, `Order.NotOnMenuDate` → 422 |
| **R28** | A student keeps **one cart per menu date** for a new order (D60): dishes, each once with a quantity of at least 1, and the chosen pickup window or none. Saving sends the whole cart (the last save wins); the request is checked first, then the day's orders must still be open (R1), a menu published that day, each dish on it and the window one of its slots. Saving reserves no portion and books no place: stock and capacity are checked when the order is placed (R3, R4), so a cart may hold more than is left. A cart with no lines and no window deletes the day's cart, at any time and with no menu needed. Each save also removes the student's carts for days before today; placing the order removes the day's cart in the same save, so a refused order keeps it. A day with no cart, or whose orders have closed, reads as an empty cart. | `Cart.CanSave`, `Cart.Create`, `Cart.Replace` + `SaveCart`, `GetCart` and `PlaceOrder` handlers + the `Carts` table (unique (`StudentId`, `MenuDate`), the lines as JSON, deleted with the account) | `Cart.MenuDateRequired`, `Cart.MenuItemRequired`, `Cart.InvalidQuantity`, `Cart.DuplicateLine` → 400, `DailyMenu.NotFound` → 404, `Order.OrdersClosed`, `DailyMenu.ItemNotOnMenu`, `PickupSlot.NotFound` → 422 |
| **R29** | **One order holds at most a share of each dish** (D61): at most `max(1, floor(MaxShareOfDishPercent / 100 × PortionsTotal))` portions of a dish, where `PortionsTotal` is the portions cooked for it on that day's menu and the share is `Canteen:MaxShareOfDishPercent` (20 by default, 1 to 100): with 20 %, 5 cooked allow 1, 10 allow 2, 40 allow 8. Placing an order, changing one (every line of the full new list, so an order placed above the share before R29 stays as it is until it changes, and then must fit) and saving a cart are each checked; a manager's change of a dish's portions (R14) changes its limit, and orders already placed are not touched. Every menu answer gives each dish's `maxPerOrder`, so the cart stops there with no rule of its own. A refusal is not demand turned away (R19). | `DailyMenuEntry.MaxPerOrder`, `DailyMenu.CheckShare` + `PlaceOrder`, `UpdateOrder` and `SaveCart` handlers; `MenuEntryResponse.MaxPerOrder` | `Order.TooManyPortions` → 422 |
| **R30** | **Too many wrong sign-ins lock the sign-in for a while** (D62): `Canteen:SignInFailuresPerEmail` (5) wrong sign-ins for one email within `SignInLockMinutes` (15) lock that email's sign-in until enough of them are that old (with 5, until the oldest is 15 minutes old); `SignInFailuresPerAddress` (50; 500 in Development, §17) from one client address lock that address the same way. While locked, every sign-in is refused, the right password too, and nothing is checked or counted. A wrong password, an unknown email, an empty field, a deactivated account and the administrator's missing or wrong code each count one (a blank email for the address only); a successful sign-in clears the email's count, and so does a student's password reset (R25), which shows they read the inbox; an address's count only ends with time. Kept in memory: an API restart clears every count. | `SignInThrottle` (`ISignInThrottle`, on `TimeProvider`) + `SignIn` and `ResetPassword` handlers; `ErrorHttpMapping.ToProblem(error, response)` writes `Retry-After` | `Account.TooManySignIns` → 429 with `Retry-After` (seconds) |
| **R31** | **A student rates each dish of their own picked-up order**, thumbs up or down (D65), until `DishRating.RatingDays` (7) days after the order's menu date by the canteen clock (`TimeProvider`), that day included; a rating can be changed in that time, never removed. One rating per order and dish, outside the `Order` aggregate, so rating never changes the order (nor its `Version`). The request first: at least one rating, each with a dish and `liked`, each dish once; then the order: another student's or an unknown one is not found (R16), then picked up, within the days, every dish on it. Students' orders (route 16) give each line its rating and each order whether it can be rated today (`canRate`); the period report (route 30) counts each dish's ratings on the picked-up orders of its days, so an order whose pickup an undo took back (R27) keeps its ratings uncounted until it is picked up again. | `DishRating.CanRate`, `DishRating.Rate`, `DishRating.IsOpen` + `RateOrderDishes` handler (+ `GetMyOrders`' `canRate`) + the unique (`OrderId`, `MenuItemId`) index of `DishRatings` | `DishRating.EmptyRatings`, `DishRating.MenuItemRequired`, `DishRating.LikedRequired`, `DishRating.DuplicateDish`, `DishRating.DishNotOnOrder` → 400, `Order.NotFound` → 404, `DishRating.OrderNotPickedUp` → 409, `DishRating.RatingClosed` → 422 |
| **R32** | **An order says how it is paid** (D66): `Wallet` (charged from the student's prepaid wallet when placed) or `AtCounter` (paid in cash at pickup), named in any case; a request with none is `AtCounter`, so older clients keep working, and the method never changes after placing. Each line keeps its dish's price, in RON, from when it was put on the order: a later change of the dish's price never changes it, a dish kept by a change (R20) keeps its price and a new one takes its price then. The order's total is the sum of its lines. Lines older than payments took their dish's price on the day of the migration (`AddWallets`). | `Order.ParsePayment`, `Order.Place`, `Order.Change`, `Order.TotalAfter` + `PlaceOrder` and `UpdateOrder` handlers (the dishes' prices) | `Order.PaymentInvalid` → 400 |
| **R33** | ⚠️ **A wallet never goes below zero** (D66). Each student has at most one wallet, a ledger whose entries are only ever added: top-ups and refunds in, charges and payouts out; the balance is their sum, never stored apart. A `Wallet` order is checked against the balance before anything is reserved and charged its total **in the same save** as the order; a change charges or refunds the difference in its save, refused like a new order when the balance is short; a cancel (R2) refunds the whole charge; a no-show (R6) and an undo (R27) move no money. A student with no wallet yet has nothing to pay with. Two requests that both read the balance cannot both spend it: the wallet has a `Version` token, so the second save is a conflict, retried once by `PlaceOrder` and `UpdateOrder` (R5, D1). Every entry has a unique reference (an order's are `order:{id}:{n}`, a counter top-up's `counter:{id}`, a top-up by card's `card:{checkout}`, a payout's `payout:{id}`), so the same move is never written twice. Money comes in by the counter's top-up (R34) or by card (R35) and goes out by the counter's payout (R34). | `Wallet` (`CanCharge`, `Charge`, `Refund`, `RefundAll`, `TopUp`, `TopUpByCard`, `PayOut`) + `PlaceOrder`, `UpdateOrder`, `CancelOrder`, `TopUpWallet` and `PayOutWallet` handlers + the `Wallets` (unique `StudentId`, `Version`) and `WalletEntries` (unique `Reference`) tables | `Wallet.InsufficientFunds` → 422, `Wallet.NotFound` → 404, `Concurrency.Conflict` → 409 |
| **R34** | **Counter staff pay money into and out of a student's wallet** (D66). The student is found by email, as accounts are (trimmed, any case); only a student has a wallet, so an unknown email and a staff or administrator account are not found. A top-up at the counter is 1 to 500 RON with at most 2 decimals (a third decimal is refused, never rounded), and the first one opens the wallet. A payout hands over the whole balance in cash and leaves 0 (before an account is deleted, D68); no wallet, or an empty one, has nothing to pay out. Each entry records the counter account and the time. Top-ups and payouts are not takings: the day's takings (routes 17 and 30) count only the money of that menu day's orders. A lost race on the wallet is retried once (R5, D1). | `TopUpRange.Counter` + `TopUpWallet` and `PayOutWallet` handlers (`Shared/WalletStudent`) + `Wallet.TopUp`, `Wallet.PayOut` | `Account.EmailRequired` / `EmailInvalid` → 400, `Wallet.InvalidTopUp` → 400, `Account.NotFound` → 404, `Wallet.Empty` → 422 |
| **R35** | **A student tops up their own wallet by card, on the payment provider's page** (D67): 10 to 500 RON with at most 2 decimals. Starting one only opens a checkout page; nothing is stored or credited. **The money comes in only with an event the provider signed,** never because the browser came back: the signature is checked over the exact body, at most 5 minutes old by `TimeProvider`; the checkout must be paid, in test mode, opened by this API (its metadata names the student and the amount) and for exactly that amount in RON. Each checkout is credited once (`card:{checkout}` in the ledger), however many times or at once its event arrives; a lost race is retried once (R5, D1), and after a second one the provider sends the event again. A signed event with nothing of ours to credit is a 200 that changes nothing, and is logged when it is a checkout. The entry has no staff account, which is how the history tells it from the counter's. A live key stops the API from starting, whatever the mode; the fake provider runs only in Development. | `TopUpRange.Card` + `StartCardTopUp` and `ConfirmCardTopUp` handlers + `Wallet.TopUpByCard` + `StripeEventReader` (signature, age, what the event says) + `PaymentOptions`, `PaymentOptionsCheck` (at startup) | `Wallet.InvalidTopUp` → 400, `Payment.InvalidSignature` → 400, `Payment.Unavailable` → 503, `Concurrency.Conflict` → 409 |
| **R36** | **Every account changes its own profile** (D68): the display name (1 to 100 characters, trimmed, as R15), the **preferred language** (`en`, `ro` or `fr`, any case, stored lower case) and, for a student only, the **allergens hidden on the menu** (names of R22's list, `[]` hides none). A field left out keeps its value, so the language switch sends only the language. The email never changes (D53). **Every email to an account is written in its stored language;** the page's `language` counts only while the account has none (a sign-up, before the account exists, always uses the page's). | `Account.ChangeProfile`, `Account.EmailLanguage` + `UpdateMyProfile` handler (allergen names first) + `SendPasswordResetCode` and `PlaceOrder` handlers (the email's language) | `Account.NameRequired`, `Account.NameTooLong`, `Account.LanguageInvalid`, `Account.AllergensStudentsOnly`, `Account.AllergensInvalid`, `MenuItem.UnknownAllergen` → 400 |
| **R37** | **A student deletes their own account** (D68), giving the current password. Refused while an order is still to collect (`Placed`, for today or a later day: cancel it first) and while the wallet holds money (the counter pays it out first, R34). Then the account is removed and its records are **anonymised, not deleted**: orders, ratings, the wallet and its ledger keep the id of an account that no longer exists, so they lead to no one (the counter shows no name) and the reports, takings and the forecast's history stay true; the cart and any password reset go with the account (their foreign keys cascade). The session ends, and every other session at its next request (R18). Staff accounts are deactivated, never deleted (D42). | `DeleteMyAccount` handler (`IOrderRepository.HasOrderToCollectAsync`, the wallet's balance; an existing wallet is saved under its `Version` with the removal, so a racing top-up conflicts) + `IAccountRepository.RemoveAsync` + `SessionCheck` | `Account.CurrentPasswordWrong` → 422, `Account.HasOrderToCollect`, `Account.WalletNotEmpty` → 409 |

**Time rules are always computed from `TimeProvider`.** No `DateTime.Now`, `DateTime.UtcNow`, `DateTime.Today`, `DateTimeOffset.Now` or `DateTimeOffset.UtcNow` anywhere in `src/` (a Claude Code hook rejects it on write, and CI fails if it finds one, see [§13](#13-how-we-work)). Instants are stored as UTC; the cutoff is evaluated in the configured time zone, so **10:00 local is 07:00 UTC in summer time (EEST) and 08:00 UTC in winter time (EET)**. The DST switches themselves (Sun 25 Oct 2026, Sun 28 Mar 2027) fall on weekends, when there are no menus; what the tests must cover is the working days on each side, for example Fri 23 Oct 2026 (cutoff 07:00 UTC) and Mon 26 Oct 2026 (cutoff 08:00 UTC).

---

## 6. Use cases

### 6.1 Use case diagram

```mermaid
flowchart LR
    STU["👤 Student"]
    STF["👤 Kitchen / counter staff"]
    MGR["👤 Canteen manager"]
    CLK["⏱️ Clock - TimeProvider"]
    DEV["👤 ML maintainer"]
    PAY["💳 Stripe, test mode"]

    subgraph API["CampusCanteen API"]
        UC1(["UC-01 Create menu item"])
        UC14(["UC-14 Manage menu items"])
        UC2(["UC-02 Publish daily menu"])
        UC15(["UC-15 Manage daily menus"])
        UC3(["UC-03 View daily menu"])
        UC4(["UC-04 Place order"])
        UC5(["UC-05 Cancel order"])
        UC6(["UC-06 Mark order picked up"])
        UC7(["UC-07 Mark order no-show"])
        UC8(["UC-08 View my orders"])
        UC9(["UC-09 View daily report"])
        UC22(["UC-22 View period report"])
        UC10(["UC-10 Get demand forecast"])
        UC23(["UC-23 Check forecast accuracy"])
        UC19(["UC-19 View the day's orders at the counter"])
        UC31(["UC-31 Rate the dishes of a picked-up order"])
        UC32(["UC-32 View my wallet"])
        UC33(["UC-33 Top up a wallet at the counter"])
        UC34(["UC-34 Pay out a wallet"])
        UC35(["UC-35 Top up my wallet by card"])
    end

    subgraph TOOLS["Console tools"]
        UC11(["UC-11 Seed synthetic history"])
        UC13(["UC-13 Evaluate model vs baseline"])
    end

    MGR --- UC1
    MGR --- UC14
    MGR --- UC2
    MGR --- UC15
    MGR --- UC9
    MGR --- UC10
    MGR --- UC22
    MGR --- UC23
    STU --- UC3
    STU --- UC4
    STU --- UC5
    STU --- UC8
    STU --- UC31
    STU --- UC32
    STU --- UC35
    STF --- UC3
    STF --- UC6
    STF --- UC7
    STF --- UC19
    STF --- UC33
    STF --- UC34
    CLK -.- UC4
    CLK -.- UC5
    CLK -.- UC7
    CLK -.- UC15
    CLK -.- UC31
    PAY --- UC35
    DEV --- UC11
    DEV --- UC13

    UC4 -.->|includes| UC3
    UC6 -.->|finds the order in| UC19
    UC7 -.->|finds the order in| UC19
    UC31 -.->|rates an order of| UC8
    UC4 -.->|pays from| UC32
    UC10 -.->|uses data of| UC9
    UC13 -.->|uses data of| UC9
    UC2 -.->|informed by| UC10
```

### 6.2 Use case summary

| ID | Use case | Primary actor | Slice(s) | Rules | Owner |
| --- | --- | --- | --- | --- | --- |
| UC-01 | Create menu item (with its description and allergens since Sprint 6) | Manager | `CreateMenuItem` | R12, R21, R22 | M1 |
| UC-14 | Manage menu items: view one, list, update (incl. deactivate), delete | Manager | `GetMenuItemById`, `GetMenuItems`, `UpdateMenuItem`, `DeleteMenuItem` | R12, R13, R21, R22 | M5 (reads), M1 (writes) |
| UC-02 | Publish daily menu (dishes, portions, pickup slots) | Manager | `PublishDailyMenu` | R9 | M2 |
| UC-15 | Manage daily menus: view one by id, list, update, delete | Manager | `GetDailyMenuById`, `GetDailyMenus`, `UpdateDailyMenu`, `DeleteDailyMenu` | R14 | M3 (reads), M2 (writes) |
| UC-03 | View the menu of a date with portions left per dish, and capacity and booked count per pickup slot | Student, staff | `GetDailyMenu` | – | M2 |
| UC-04 | Place order (since Sprint 7 it also removes the day's cart, D60) | Student | `PlaceOrder` | R1, R3, R4, R5, R11, R28, R29, R32, R33 | M3 |
| UC-05 | Cancel order (their own) | Student | `CancelOrder` | R2, R5, R8, R16, R33 | M3 |
| UC-06 | Mark order picked up | Counter staff | `MarkPickedUp` | R7 | M4 |
| UC-07 | Mark order no-show | Counter staff | `MarkNoShow` | R6, R8 | M4 |
| UC-08 | View my orders | Student | `GetMyOrders` | R16 | M1 |
| UC-09 | View daily report (portions per dish, no entity loading) | Manager | `GetDailyReport` | – | M4 |
| UC-10 | Get demand forecast for the next working days | Manager / cook | `GetDemandForecast` | R10 | M5 |
| UC-11, UC-13 | Seed, Evaluate (UC-12 *Train* was dropped, D36) | ML maintainer | console tools | – | M5 |
| UC-16 | Register as a student (Sprint 5, D42; replaced by UC-24 in Sprint 6, its route retired) | Student | `RegisterStudent` (removed, D53) | R15 | M1 |
| UC-17 | Sign in, see who is signed in, sign out (Sprint 5, D42) | Everyone | `SignIn`, `GetMe`, sign-out | R17, R18, R30 | M1 |
| UC-18 | Manage staff accounts: list, create, change role, deactivate and reactivate (Sprint 5, D42); give one a new password (Sprint 7, D58) | Administrator | `GetStaffAccounts`, `CreateStaffAccount`, `UpdateStaffAccount`, `ResetStaffPassword` | R15, R18, R26 | M1 |
| UC-19 | View the day's orders at the counter, to find the one to mark picked up or a no-show (UC-06, UC-07; Sprint 5) | Counter staff | `GetDayOrders` | R16 | M1 |
| UC-20 | Change order (their own): its dishes, quantities and pickup window, before the cutoff (Sprint 6) | Student | `UpdateOrder` | R3, R4, R5, R16, R19, R20, R29, R32, R33 | M3 |
| UC-21 | Download the forecast log as CSV for a range of days, for the teacher's AI log (§10.8; Sprint 6, D51) | Administrator | `GetForecastLog` | R16 | M1 |
| UC-22 | View period report: totals, per-day and per-dish figures summed over a date range, no entity loading (Sprint 6) | Manager | `GetPeriodReport` | R16, R19 | M4 |
| UC-23 | Check the forecast's one-working-day-ahead accuracy against the baseline (Sprint 6, D52) | Manager | `GetForecastAccuracy` | R10 | M5 |
| UC-24 | Sign up as a student with a university email and the code sent to it (Sprint 6, D53; replaces UC-16) | Student | `SendRegistrationCode`, `VerifyRegistration` | R15, R23, R24 | M1 |
| UC-25 | View my cart of a day, on any device and after signing in again (Sprint 7, D60) | Student | `GetCart` | R1, R16, R28 | M1 |
| UC-26 | Save my cart of a day as I fill it, or empty it (Sprint 7, D60) | Student | `SaveCart` | R1, R16, R28, R29 | M1 |
| UC-27 | Change my own password, giving the current one; my other sessions end (Sprint 7, D58) | Everyone | `ChangePassword` | R15, R26 | M1 |
| UC-28 | Reset my forgotten password with a code emailed to me (Sprint 7, D58) | Student | `SendPasswordResetCode`, `ResetPassword` | R15, R25, R26 | M1 |
| UC-29 | Undo a pickup or no-show mark on the order's menu date (Sprint 7, D59) | Counter staff | `UndoOrderMark` | R16, R27 | M5 |
| UC-30 | Find a student's order by scanning the QR code on their ticket, then mark it as in UC-06 (Sprint 7, D64; in the UI only, over UC-19's list) | Counter staff | `GetDayOrders` | R16 | M1 |
| UC-31 | Rate the dishes of a picked-up order, thumbs up or down, until 7 days after its day (Sprint 7, D65) | Student | `RateOrderDishes`, `GetMyOrders` | R16, R31 | M1 |
| UC-32 | View my wallet: the balance and its history, newest first (Sprint 8, D66) | Student | `GetMyWallet` | R16, R33 | M1 |
| UC-33 | Top up a student's wallet with cash at the counter, finding the student by email (Sprint 8, D66) | Counter staff | `TopUpWallet` | R5, R16, R33, R34 | M1 |
| UC-34 | Pay a student's whole balance out in cash, before their account is deleted (Sprint 8, D66, D68) | Counter staff | `PayOutWallet` | R5, R16, R33, R34 | M1 |
| UC-35 | Top up my own wallet by card: the amount, then the provider's checkout page, then back to the wallet, credited by the provider's signed event (Sprint 8, D67) | Student, Stripe | `StartCardTopUp`, `ConfirmCardTopUp` | R5, R16, R33, R35 | M1 |
| UC-36 | View and change my profile: name, language, and (a student) the allergens hidden on the menu (Sprint 8, D68) | Everyone | `GetMyProfile`, `UpdateMyProfile` | R16, R36 | M1 |
| UC-37 | Download my data as one JSON file (Sprint 8, D68) | Student | `GetMyData` | R16 | M1 |
| UC-38 | Delete my account with my password, once nothing is to collect and the wallet is empty (Sprint 8, D68) | Student | `DeleteMyAccount` | R16, R37 | M1 |
| UC-39 | List and search the students, deactivate and reactivate one (Sprint 8, D68) | Administrator | `GetStudentAccounts`, `UpdateStudentAccount` | R16, R18 | M1 |

### 6.3 Detailed use case: UC-04 Place order (the critical one)

| **Actor** | Student |
| --- | --- |
| **Preconditions** | A menu is published for the date; the student knows its dishes and slots (UC-03). |
| **Trigger** | A signed-in student sends `POST /api/v1/orders` with `menuDate`, `pickupStart` (the chosen slot, named by its start time) and `lines[]` (`menuItemId`, `quantity`), and optionally `payment` (`Wallet` or `AtCounter`, R32); the student is the signed-in account (R16). |
| **Main success scenario** | The first check that fails decides the answer, and nothing is written. 1. Validate the request alone, before reading anything stored (`Order.CanPlace`): a student, a date, ≥ 1 line, quantity ≥ 1, each dish once; then the payment method (`Order.ParsePayment`, R32); so a malformed request is always a 400, whatever the menu holds. 2. Read `now` from `TimeProvider`; check R1. 3. Load the `DailyMenu` for the date; check that the student has no active order for that date (R11) and that every dish exists and is active; price each line at its dish's price now (R32); for a `Wallet` order, load the student's wallet and check it holds the total (R33). 4. Reserve portions for every line (R4) and book the pickup slot (R3). 5. Create the `Order` in status `Placed`; a `Wallet` order is charged its total on the wallet. 6. Unit of Work commits once, the order and the charge together; EF Core gives every touched entry and slot a new `Version` ([§9.2](#92-design-notes-for-sqlite)). 7. Email the student a confirmation of the saved order in the request's optional `language` (D63: the day, the window, each dish with its amount, the total); a send that fails is logged and changes nothing. 8. Return **201 Created** with the order in the body; no `Location` header, since no endpoint reads one order back (D24). If the commit loses a race (`Concurrency.Conflict`), reset the tracked state and run steps 2–6 once more (D1). |
| **A0 Malformed request** | 400 `Order.StudentRequired` (the domain's own guard: through the API the student is always the signed-in account, R16), `Order.MenuDateRequired`, `Order.EmptyLines`, `Order.InvalidQuantity`, `Order.MenuItemRequired` or `Order.DuplicateLine`. Nothing is read or written. |
| **A1 Menu not published** | 404 `DailyMenu.NotFound`. |
| **A2 After 10:00** | 422 `Order.OrdersClosed`. Nothing is written. |
| **A3 Not enough portions** | 409 `DailyMenu.SoldOut` with the dish id. Nothing is written. |
| **A4 Slot full** | 409 `PickupSlot.Full`. Nothing is written. |
| **A5 Unknown dish or slot** | 422 `DailyMenu.ItemNotOnMenu` / `PickupSlot.NotFound`. Nothing is written. |
| **A6 Student already ordered** | 409 `Order.AlreadyExists`. Nothing is written. |
| **A7 Concurrent conflict** | Another request changed the same entry or slot between read and write: the handler resets the Unit of Work, re-reads, and retries **once** from step 2 (decision D1); if it conflicts again → 409 `Concurrency.Conflict`. The same retry turns two parallel orders of one student into `Order.AlreadyExists`: the unique index refuses the second save, and the retry finds the first order. |
| **A8 Dish unknown or inactive** | 422 `DailyMenu.UnknownMenuItem` / `MenuItem.Inactive`. Nothing is written. |
| **A9 Wallet too low** (D66) | 422 `Wallet.InsufficientFunds`, also for a student with no wallet yet; checked before anything is reserved. Nothing is written. An unknown `payment` is A0's 400 `Order.PaymentInvalid`. |
| **Postconditions** | `PortionsLeft` decreased by exactly the ordered quantity and is ≥ 0; slot `Booked` ≤ `Capacity`; a `Wallet` order's wallet holds its total less and never below zero. |

**Acceptance criteria (Given / When / Then), as they will appear in the issue:**

- *Given* a dish with `PortionsLeft = 1` *when* two students order it at the same moment *then* exactly one gets 201, the other gets 409, and `PortionsLeft = 0`.
- *Given* the clock shows 09:59:59 local *when* a student orders *then* 201; *given* 10:00:00 *then* 422 `Order.OrdersClosed`.
- *Given* a slot with `Booked = Capacity` *when* a student picks that slot *then* 409 `PickupSlot.Full`.

---

## 7. API surface

Proposed routes. The forecast route is the one from the brief. Each resource has a `<Resource>Endpoints.cs` file that creates the `MapGroup` and calls each slice's `Map` method (Sprint 1).

| # | Slice | Method & route | Type | Who may call it | Success | Origin | Owner |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | CreateMenuItem | `POST /api/v1/menu-items` (`name`, `category`, `price`, and since Sprint 6 an optional `description` and `allergens`, a list of names from the EU's 14, R21, R22); every menu-item response carries `description` (empty when none) and `allergens` (names in the list's order, empty when none) | Command | Manager | 201 | brief + CRUD | M1 |
| 2 | GetMenuItemById | `GET /api/v1/menu-items/{id}` | Query | Signed in | 200 | CRUD | M5 |
| 3 | GetMenuItems | `GET /api/v1/menu-items?category=&isActive=` | Query | Signed in | 200 | CRUD | M5 |
| 4 | UpdateMenuItem | `PUT /api/v1/menu-items/{id}` (`isActive`: `false` deactivates, `true` reactivates, omitted keeps the current state; `description` and `allergens`: omitted keep the dish's own, `""` and `[]` clear them) | Command | Manager | 200 | CRUD | M1 |
| 5 | DeleteMenuItem | `DELETE /api/v1/menu-items/{id}` | Command | Manager | 204 | CRUD | M1 |
| 6 | PublishDailyMenu | `POST /api/v1/daily-menus`; every menu answer (routes 6 to 10) gives each dish `portionsTotal`, `portionsLeft` and, since Sprint 7, `maxPerOrder`: the most one order may hold of it (R29, D61) | Command | Manager | 201 | brief + CRUD | M2 |
| 7 | GetDailyMenuById | `GET /api/v1/daily-menus/{id}` | Query | Signed in | 200 | CRUD | M3 |
| 8 | GetDailyMenus | `GET /api/v1/daily-menus?from=&to=` | Query | Signed in | 200 | CRUD | M3 |
| 9 | GetDailyMenu | `GET /api/v1/daily-menus/by-date/{date}` | Query | Signed in | 200 | brief | M2 |
| 10 | UpdateDailyMenu | `PUT /api/v1/daily-menus/{id}` | Command | Manager | 200 | CRUD | M2 |
| 11 | DeleteDailyMenu | `DELETE /api/v1/daily-menus/{id}` | Command | Manager | 204 | CRUD | M2 |
| 12 | PlaceOrder | `POST /api/v1/orders` (`menuDate`, `pickupStart`, `lines`, and since Sprint 7 an optional `language` as route 32; since Sprint 8 an optional `payment`, `Wallet` or `AtCounter`, none is `AtCounter`, R32; the student is the signed-in account, D42); a `Wallet` order is charged in the same save (R33); the 201 gives `payment`, `total` and each line's `unitPrice`; once saved, the student is emailed a confirmation in that language (D63), and a failed send is still 201 | Command | Student | 201 | brief | M3 |
| 13 | CancelOrder | `POST /api/v1/orders/{id}/cancel`; a `Wallet` order's whole charge goes back to the wallet (R33) | Command | Student (own order) | 204 | brief | M3 |
| 14 | MarkPickedUp | `POST /api/v1/orders/{id}/pickup` | Command | Counter staff | 204 | brief | M4 |
| 15 | MarkNoShow | `POST /api/v1/orders/{id}/no-show` | Command | Counter staff | 204 | brief | M4 |
| 16 | GetMyOrders | `GET /api/v1/me/orders?from=&to=&page=` (the signed-in student's own, D42); each order says whether it can be rated today (`canRate`) and each line gives the student's rating, `liked` (`true`, `false` or `null`; R31, D65); since Sprint 8 each order gives its `payment` and `total` and each line its `unitPrice` (R32) | Query | Student (own orders) | 200 | brief | M1 |
| 17 | GetDailyReport | `GET /api/v1/reports/daily?date=`; per dish and for the day also `turnedAway`, the portions sold-out refusals asked for (R19, D47); since Sprint 8 the day's `takings` in RON (D66): `takenWallet` (what wallet orders not cancelled still hold, charges less refunds), `takenCounter` (the totals of `AtCounter` orders picked up), `refunded` (every refund to a wallet) and `keptFromNoShows` (the part of `takenWallet` from no-shows); top-ups and payouts are not takings (R34) | Query (projection) | Manager | 200 | brief | M4 |
| 18 | GetDemandForecast | `GET /api/v1/menu/forecast?days=5`, also `GET /api/menu/forecast?days=5` (the brief's route, D17); `days` 1..10, default 5 | Query (AI) | Manager | 200 | brief | M5 |
| 19 | GetCanteenSettings | `GET /api/v1/canteen/settings` (time zone, `orderCutoffLocal`, the canteen's `today`, `todayOrdersClosed`, `nowLocal` (the canteen-local time of the answer, to the second, for the cutoff countdown; Sprint 5 A3), and the default pickup windows: `pickupStartLocal`, `pickupEndLocal`, `pickupWindowMinutes`, `maxOrdersPerWindow`) | Query | Open | 200 | frontend (D3, D31) | M1 |
| 20 | ~~RegisterStudent~~ | **Retired in Sprint 6 (D53, step EV2):** was `POST /api/v1/accounts/register`; a student signs up through routes 32 and 33. The route now answers 404 | – | – | – | D42, D53 | M1 |
| 21 | SignIn | `POST /api/v1/auth/sign-in` (`email`, `password`, and `code` for the administrator, R17); one route for every role, sets the HTTP-only cookie `CampusCanteen.Auth`; too many wrong sign-ins lock an email or a client address for a while (R30: 429 with `Retry-After`) | Command | Open | 200 | D42 | M1 |
| 22 | SignOut | `POST /api/v1/auth/sign-out`; clears the cookie, also when nobody was signed in (no handler: nothing stored changes) | – | Open | 204 | D42 | M1 |
| 23 | GetMe | `GET /api/v1/auth/me`; the signed-in account (`id`, `email`, `name`, `role`), 401 without a valid cookie | Query | Signed in | 200 | D42 | M1 |
| 24 | GetStaffAccounts | `GET /api/v1/accounts/staff`; managers and counter staff, active or not (`id`, `email`, `name`, `role`, `isActive`), by name | Query | Administrator | 200 | D42 (R18) | M1 |
| 25 | CreateStaffAccount | `POST /api/v1/accounts/staff` (`email`, `name`, `password`, `role`: `Manager` or `CounterStaff`); active from the start, no `Location` (no route for one account) | Command | Administrator | 201 | D42 (R18) | M1 |
| 26 | UpdateStaffAccount | `PUT /api/v1/accounts/staff/{id}` (`role`, `isActive`; an omitted field keeps its value); a student's or an administrator's id is 404 | Command | Administrator | 200 | D42 (R18) | M1 |
| 27 | GetDayOrders | `GET /api/v1/orders?date=` (required: a missing one is 400 `Order.MenuDateRequired`); the date's orders that are not cancelled, by pickup start, then the student's name: `id`, `studentName`, `pickupStart`, `pickupEnd`, `status`, `lines` (`menuItemId`, `name`, `quantity`, `unitPrice`), and since Sprint 8 `payment` and `total`, what the counter takes in cash for an `AtCounter` order (R32); any date, no paging (a day holds at most windows × capacity orders), none that day is an empty list (UC-19) | Query (projection) | Counter staff | 200 | Sprint 5 (UC-06, UC-07) | M1 |
| 28 | UpdateOrder | `PUT /api/v1/orders/{id}` (`pickupStart`, `lines`: the full new list of dishes; the date never changes, R20); 200 with the order in `PlaceOrder`'s shape; an unchanged order saves nothing; a `Wallet` order is charged or refunded the difference (R33) | Command | Student (own order) | 200 | Sprint 6 (R20) | M3 |
| 29 | GetForecastLog | `GET /api/v1/forecast/logs?from=&to=` (canteen-local days, both required and both included, at most 366 days); the `ForecastLogs` rows of those days as a CSV download (`text/csv; charset=utf-8`, `Content-Disposition: attachment; filename=campuscanteen-forecast-log-<from>-<to>.csv`, UTF-8 with a byte-order mark, one column per field, oldest first); none is a file with only its header (§10.8). Not on the brief's `/api` alias | Query (projection) | Administrator | 200 | Sprint 6 (D51) | M1 |
| 30 | GetPeriodReport | `GET /api/v1/reports/period?from=&to=` (canteen-local days, both required and both included, at most 92 days); `totals` (`daysWithMenu`, `cooked`, `ordered`, `pickedUp`, `noShow`, `turnedAway`, `noShowRate`), `days` (oldest first; since Sprint 8 each with its `takings` as route 17's, all zeros on a day with none, and `totals.takings` their sum, D66) and `dishes` (by name; each with `thumbsUp`, `ratings` and `likedShare`, the share of thumbs up to 4 decimals, `null` with no rating, never 0: R31, D65); empty period returns empty lists and zero totals. Not on the brief's `/api` alias | Query (projection) | Manager | 200 | Sprint 6 | M4 |
| 31 | GetForecastAccuracy | `GET /api/v1/menu/forecast/accuracy?days=10` (default 10, 5–20); one-day-ahead accuracy for the latest ordered working days, with the answering forecaster and baseline MAE/MAPE and daily rows. Not on the brief's `/api` alias (§10.9, D52) | Query (AI) | Manager | 200 | Sprint 6 (FA1, D52) | M5 |
| 32 | SendRegistrationCode | `POST /api/v1/accounts/register/code` (`email`, `name`, `password`, optional `language`: `ro`, `en` or `fr`, any other or none is English, D57); a university email (R23) with no account: keeps a pending registration and emails a 6-digit code in that language (the subject still ends with the code); asked again for the same email after 60 s, a new code (R24); **202** with `email`, `expiresAt`, `resendAt` (UTC), never the code | Command | Open | 202 | Sprint 6 (D53) | M1 |
| 33 | VerifyRegistration | `POST /api/v1/accounts/register/verify` (`email`, `code`); the code from the email makes the student account and removes the pending registration (R24); 201 with the account, as route 20 did; it does not sign in | Command | Open | 201 | Sprint 6 (D53) | M1 |
| 34 | GetLatestDevCode | `GET /api/v1/dev/mail/latest-code?to=`; **Development only, with `Email:Mode` `PickupFolder`** (never mapped elsewhere): `to`, `code`, `sentAt` of the last code written to the pickup folder for that address, so Newman and the end-to-end tests can sign up (D53); no address `Dev.ToRequired` 400, none sent `Dev.NoMail` 404. No handler: it reads a development folder, not the canteen's data | – | Open | 200 | D53 | M1 |
| 35 | GetCart | `GET /api/v1/cart?date=` (required: a missing one is 400 `Cart.MenuDateRequired`); the signed-in student's cart of that menu date: `date`, `pickupStart` (or `null`) and `lines` (`menuItemId`, `quantity`) as saved, dishes since taken off the menu included; no cart, or a day whose orders have closed, is the same with no window and no lines (UC-25, D60) | Query | Student (own cart) | 200 | Sprint 7 (D60) | M1 |
| 36 | SaveCart | `PUT /api/v1/cart` (`date`, `pickupStart` or `null`, `lines`: the whole cart); checked by R28, nothing reserved or booked; no lines and no window deletes the day's cart; the last save wins (two first saves at once: the loser is retried once, D1) (UC-26, D60) | Command | Student (own cart) | 204 | Sprint 7 (D60) | M1 |
| 37 | SendPasswordResetCode | `POST /api/v1/accounts/password/reset/code` (`email`, optional `language` as route 32); **202 with no body for every email of the right shape** (R25): only a student gets a 6-digit code by email (its subject ends with the code), not again within 60 s; an email of the wrong shape is 400 (UC-28) | Command | Open | 202 | Sprint 7 (D58) | M1 |
| 38 | ResetPassword | `POST /api/v1/accounts/password/reset` (`email`, `code`, `newPassword` by R15); the emailed code sets the student's new password and ends every session of the account (R25, R26); an unknown email, a non-student and no reset waiting answer `Account.CodeWrong`; it does not sign in, but lifts the email's sign-in lock (R30) (UC-28) | Command | Open | 204 | Sprint 7 (D58) | M1 |
| 39 | ChangePassword | `PUT /api/v1/me/password` (`currentPassword`, `newPassword`); the signed-in account's own password (R26, D58): the new one by R15 first, then the current one; every other session of the account ends, and this one gets a new cookie and stays signed in (UC-27) | Command | Signed in | 204 | Sprint 7 (D58) | M1 |
| 40 | ResetStaffPassword | `PUT /api/v1/accounts/staff/{id}/password` (`password`, by R15); a student's or an administrator's id is 404, as route 26; the account's sessions end (R26, D58) | Command | Administrator | 204 | Sprint 7 (D58) | M1 |
| 41 | UndoOrderMark | `POST /api/v1/orders/{id}/undo-mark`; returns `PickedUp` or `NoShow` to `Placed` on the order's menu date; no stock or slot moves (UC-29, R27, D59) | Command | Counter staff | 204 | Sprint 7 (D59) | M5 |
| 42 | RateOrderDishes | `PUT /api/v1/orders/{id}/ratings` (`ratings`: a list of `{ menuItemId, liked }`); the signed-in student rates dishes of their own picked-up order, thumbs up (`true`) or down (`false`), until 7 days after its day; a dish rated again gets its rating replaced (UC-31, R31, D65) | Command | Student (own orders) | 204 | Sprint 7 (D65) | M1 |
| 43 | GetMyWallet | `GET /api/v1/me/wallet?page=` (the signed-in student's own, D42); `balance` in RON and one page of `entries`, newest first (`kind` `TopUp`, `Charge`, `Refund` or `Payout`; `amount` signed, money in positive; `createdAtUtc`; for a charge or refund its `orderId` and `menuDate`; `byCard` true for a top-up by card, R35), with `page`, `pageSize` (`Canteen:WalletEntriesPageSize`, 20) and `totalCount`; no wallet yet is a balance of 0 and no entries, never 404 (UC-32, D66) | Query (projection) | Student (own wallet) | 200 | Sprint 8 (D66) | M1 |
| 44 | TopUpWallet | `POST /api/v1/wallets/top-ups` (`email`, `amount`); cash credited to the student found by email, 1 to 500 RON with at most 2 decimals; the first top-up opens the wallet; the 201 gives `entryId`, `studentId`, `email`, `name`, `amount` and the `balance` after it (UC-33, R34) | Command | Counter staff | 201 | Sprint 8 (D66) | M1 |
| 45 | PayOutWallet | `POST /api/v1/wallets/payouts` (`email`); the student's whole balance paid out in cash, the wallet left at 0 (before an account is deleted, D68); the 200 gives `entryId`, `studentId`, `email`, `name`, `amount` (the cash handed over, positive) and `balance` 0 (UC-34, R34) | Command | Counter staff | 200 | Sprint 8 (D66) | M1 |
| 46 | StartCardTopUp | `POST /api/v1/me/wallet/card-top-ups` (`amount`, 10 to 500 RON with at most 2 decimals); the 200 gives `checkoutUrl`, where the browser goes to pay: Stripe's page, or in Development route 48; nothing is stored or credited (UC-35, R35) | Command | Student (own wallet) | 200 | Sprint 8 (D67) | M1 |
| 47 | ConfirmCardTopUp | `POST /api/v1/payments/stripe/webhook`: Stripe's events, the body exactly as signed in `Stripe-Signature`, at most 256 KB; a paid checkout of ours credits its student once. The 200 gives `outcome`: `Credited`, `AlreadyCredited` or `Ignored` (R35) | Command | Open (a valid signature) | 200 | Sprint 8 (D67) | M1 |
| 48 | PayDevCheckout | `GET /api/v1/dev/checkout/{id}`; **Development only, with `Stripe:Mode` `Fake`** (never mapped elsewhere): the fake provider's checkout page, paid as soon as it is opened, through route 47's handler, then a redirect to the wallet page; an id this API did not open is 404 `Dev.NoCheckout`; no handler of its own | – | Open | 302 | Sprint 8 (D67) | M1 |
| 49 | GetMyProfile | `GET /api/v1/me/profile`; the signed-in account's `id`, `email`, `name`, `role`, `language` (`en`, `ro`, `fr` or `null` when none was chosen) and `hiddenAllergens` (names in R22's order; always `[]` for staff) (UC-36, D68) | Query | Signed in | 200 | Sprint 8 (D68) | M1 |
| 50 | UpdateMyProfile | `PUT /api/v1/me/profile` (`name`, `language`, `hiddenAllergens`; an omitted field keeps its value, `[]` hides none); 200 with route 49's answer; only a student hides allergens (R36) | Command | Signed in | 200 | Sprint 8 (D68) | M1 |
| 51 | GetMyData | `GET /api/v1/me/data`; everything stored about the signed-in student as a JSON download (`application/json`, `Content-Disposition: attachment; filename=campuscanteen-my-data-<today>.json`): `exportedAtUtc`, the `account` (never a password hash or security stamp), every order with its lines, prices and the student's ratings, the `carts`, and the `wallet` with its whole ledger (UC-37, D68) | Query | Student | 200 | Sprint 8 (D68) | M1 |
| 52 | DeleteMyAccount | `DELETE /api/v1/me` with a body (`password`, the current one); removes the signed-in student's account and anonymises their records, then clears the cookie (UC-38, R37) | Command | Student | 204 | Sprint 8 (D68) | M1 |
| 53 | GetStudentAccounts | `GET /api/v1/accounts/students?search=&page=` (`search` in the name or email, any case; `page` from 1, 20 a page, `Canteen:StudentAccountsPageSize`); `students` (`id`, `email`, `name`, `isActive`) by name then email, `page`, `pageSize`, `totalCount` (UC-39, R18) | Query | Administrator | 200 | Sprint 8 (D68) | M1 |
| 54 | UpdateStudentAccount | `PUT /api/v1/accounts/students/{id}` (`isActive`, required); deactivates or reactivates a student, whose sessions end at their next request; a staff or administrator id is 404 (UC-39, R18) | Command | Administrator | 200 | Sprint 8 (D68) | M1 |

Endpoints return `TypedResults` (201 with `Location`, 200, 202, 204, 302 (route 48 only), 400, 401, 403, 404, 409, 422, 429, 503). **Who may call it (D42, R16):** *Open* needs no account; *Signed in* is any role, the administrator included; a role name is that role only. Without a valid sign-in cookie a route that is not open answers 401 `Auth.SignInRequired`; another role answers 403 `Auth.Forbidden`. A student's id is never read from a route or a body: it is the signed-in account, and another student's order answers 404 `Order.NotFound`, as if it did not exist. The administrator manages the staff accounts (R18) and runs no canteen work. Every request with a sign-in cookie is checked against the stored account: deactivated, deleted, moved to another role or given a new password since signing in (its security stamp differs from the cookie's, or the cookie, issued before D58, has none), the session ends and the request answers as if signed out (R18, R26). Routes 37 and 38 (a student's password reset by an emailed code, R25) are open and never say whether an email has an account; route 41 is the counter's undo (D59). The policies are in `Api/Common/Auth/Policies.cs`; the `/api/v1` group (and the brief's `/api` alias) requires a signed-in account, the open routes say `AllowAnonymous()`, and each role's slice adds its policy in its `Map`. `PlaceOrder`'s 201 has no `Location`: there is no endpoint for a single order (D24). A daily menu's pickup slots are always returned in time order (`PickupSlotResponse.ListFrom`); the database keeps no order for them.
**HTTPS outside Development (D69, F1):** in any environment but Development the API redirects plain HTTP to HTTPS (307, to `HttpsRedirection:HttpsPort`), answers HTTPS with `Strict-Transport-Security` (180 days) and sends the sign-in cookie as `Secure` only; behind a reverse proxy that ends TLS, it reads `X-Forwarded-Proto` only from the proxies configured under `ForwardedHeaders` (§17). Development keeps plain `http://localhost:5080`.

**Versioning (D17):** every route lives under `/api/v1`, mapped once in `Program.cs` as a route group. A breaking change to a route or a contract gets a new group (`/api/v2`) while `/api/v1` keeps working. D53 makes one more exception: route 20 was retired inside `/api/v1` when the UI moved to routes 32 and 33 (step EV2), since it let anyone skip verification and its only clients were ours. One exception keeps the brief literally satisfied: `GetDemandForecast` also answers on the brief's own route `GET /api/menu/forecast?days=5`, with the same handler as `/api/v1/menu/forecast`. `GetForecastAccuracy` is only on `/api/v1/menu/forecast/accuracy`.

### Error → HTTP mapping (one place, in the API layer)

| `ErrorType` | HTTP | Examples |
| --- | --- | --- |
| `Validation` | 400 | `Account.RoleNotStaff`, `Account.IsActiveRequired` and `Account.InvalidPage` (routes 53 and 54, R18), `Account.LanguageInvalid`, `Account.AllergensStudentsOnly` and `Account.AllergensInvalid` (route 50, R36), `Account.TotpSecretInvalid` and `Account.TotpSecretNotAllowed` (the seed only: the API does not start), `Account.EmailRequired`, `Account.EmailInvalid`, `Account.NameRequired`, `Account.NameTooLong`, `Account.PasswordTooShort`, `Account.PasswordTooLong`, empty lines, quantity ≤ 0, empty name, price ≤ 0 after rounding to 2 decimals (D18), a description over 300 characters (`MenuItem.DescriptionTooLong`, R21), an allergen not on the list (`MenuItem.UnknownAllergen`, R22), portions or capacity ≤ 0, duplicate dish or slot, `from` after `to`, `page` below 1, a missing `date` on `GET /orders` (`Order.MenuDateRequired`), `days` outside 1..10 (`Forecast.InvalidDays`), accuracy `days` outside 5..20 (`Forecast.InvalidAccuracyDays`), a missing, reversed or longer than 366 days range on `GET /forecast/logs` (`Forecast.InvalidLogRange`), a missing, reversed or longer than 92 days period on `GET /reports/period` (`Report.PeriodRequired`, `Report.InvalidPeriod`, `Report.PeriodTooLong`), releasing a slot with no bookings (`PickupSlot.NotBooked`), a payment method other than `Wallet` or `AtCounter` (`Order.PaymentInvalid`, R32) |, `Account.EmailDomainNotAllowed` (R23), `Dev.ToRequired` (the development route), `Cart.MenuDateRequired`, `Cart.MenuItemRequired`, `Cart.InvalidQuantity`, `Cart.DuplicateLine` (R28), `DishRating.EmptyRatings`, `DishRating.MenuItemRequired`, `DishRating.LikedRequired`, `DishRating.DuplicateDish`, `DishRating.DishNotOnOrder` (R31: a dish not on the order, though it needs the stored order), `Wallet.InvalidTopUp` (R34: a top-up outside 1–500 RON or with a third decimal), `Wallet.InvalidPage` (route 43), `Payment.InvalidSignature` (route 47, R35: an event Stripe did not sign, or too old); `Wallet.InvalidTopUp` also on route 46 (10–500 RON)
| `NotFound` | 404 | `MenuItem.NotFound`, `DailyMenu.NotFound`, `Order.NotFound` (also another student's order, R16), `DailyMenu.NotFound` (also a cart saved for a day with no menu, R28), `Account.NotFound` (on the student routes, 54, an unknown id, a staff account or an administrator, D68; on the staff routes an unknown id, a student or an administrator, R18; `GET /auth/me` only if the account is deleted between the session check and the read: a session whose account is gone ends with 401 `Auth.SignInRequired`) |; `Account.RegistrationNotFound` (no sign-up waits for a code at that email, R24); `Dev.NoMail` and `Dev.NoCheckout` (the development routes); `Wallet.NotFound` (a `Wallet` order whose wallet is gone, R33); `Account.NotFound` also on the counter's top-up and payout (routes 44 and 45: an unknown email, or one that is not a student's, R34)
| `Conflict` | 409 | `Account.EmailTaken`, `Account.HasOrderToCollect` and `Account.WalletNotEmpty` (route 52: an order still to collect, money left in the wallet, R37), `Account.DuplicateId`, `Concurrency.Conflict`, `DailyMenu.SoldOut`, `PickupSlot.Full`, `Order.InvalidTransition`, `DishRating.OrderNotPickedUp` (R31), `Order.AlreadyExists`, `Order.DuplicateId`, `DailyMenu.AlreadyPublished`, `DailyMenu.InUse`, `MenuItem.DuplicateName`, `MenuItem.InUse`, `MenuItem.DuplicateId`, `DailyMenu.DuplicateId` |
| `Unauthorized` | 401 | `Account.InvalidCredentials` (an unknown email, an empty field, a wrong password and a deactivated account give the same code, D42, R18), `Account.CodeRequired` (the administrator's right password with a missing or wrong code, R17) |
| `BusinessRule` | 422 | `Order.OrdersClosed`, `Order.CancelWindowClosed`, `Order.TooEarlyForNoShow`, `Order.NotOnMenuDate`, `Order.TooManyPortions` (R29: an order, a change or a cart above a dish's share), `DishRating.RatingClosed` (R31: more than 7 days after the order's day), `Account.CurrentPasswordWrong` (R26), `DailyMenu.ItemNotOnMenu`, `DailyMenu.UnknownMenuItem`, `PickupSlot.NotFound`, `MenuItem.Inactive`, `DailyMenu.Locked`, `DailyMenu.BelowReserved`, `Forecast.NotEnoughHistory`, `Wallet.InsufficientFunds` (R33: the balance cannot pay for an order or the extra of a change), `Wallet.Empty` (R34: no wallet, or an empty one, to pay out) |, `Account.CodeExpired`, `Account.CodeWrong`, `Account.CodeAttemptsExceeded` (R24, and R25: there `CodeWrong` is also an unknown email, a non-student or no reset waiting)
| `TooManyRequests` | 429 | `Account.CodeResendTooSoon` (a new sign-up code within 60 s of the last, R24; the message says how many seconds are left and the 202 gave `resendAt`, so no `Retry-After` header, D53), `Account.TooManySignIns` (route 21 while the email or the client address is locked, R30, D62: the detail names the minutes left and the `Retry-After` header the seconds) |
| `Unavailable` | 503 | `Email.SendFailed` (the mail server refused or could not be reached; nothing is stored, D53), `Payment.Unavailable` (routes 46 and 47: card payments are off, or Stripe refused or could not be reached; nothing is paid or credited, R35) |

All errors are returned as RFC 9457 `ProblemDetails` with the error `code` in an extension field, so Postman tests can assert on the code and not only on the status. Errors raised by the HTTP layer itself, before a slice runs, get a code from `Api/Common/RequestErrors.cs`:

| HTTP | Code | When |
| --- | --- | --- |
| 400 | `Request.Malformed` | the request cannot be bound: malformed JSON, a `null` element in `entries`/`slots`, `2026-13-45` as a date, `isActive=maybe`; `detail` carries the binder's message |
| 401 | `Auth.SignInRequired` | the route needs a signed-in account and the request has no valid sign-in cookie (D42) |
| 403 | `Auth.Forbidden` | the signed-in account's role may not use the route (D42, R16) |
| 404 | `Request.UnknownRoute` | no route matches, including an id that is not a GUID on a `{id:guid}` route |
| 405 | `Request.MethodNotAllowed` | the route exists, but not for this HTTP method |
| 413 | `Request.TooLarge` | the body is over the route's limit (256 KB on route 47) or the server's |
| 500 | `Server.Unexpected` | an unhandled exception: always a bug, never an expected failure |

---

## 8. Architecture

### 8.1 Request flow (every slice looks like this from Sprint 2)

```mermaid
flowchart LR
    C["Client / Postman"] --> E["Endpoint<br/>routing + binding, no logic"]
    E --> H["Command / Query handler<br/>hand-written CQRS"]
    H --> D["Domain aggregate<br/>rules return Result"]
    H --> R["Repository / read interface"]
    H --> U["Unit of Work"]
    H --> T["TimeProvider"]
    R --> DB[("SQLite<br/>EF Core")]
    U --> DB
    H --> M["Result to HTTP mapping<br/>ProblemDetails"]
    M --> C
```

- Every slice goes endpoint → handler (since Sprint 2). The endpoint only builds the command or query from the request (`request.ToCommand()` / `ToQuery()`), calls its handler interface and maps the `Result`; it never touches a repository or the domain.
- `ICommandHandler<TCommand, TResponse>`, `ICommandHandler<TCommand>` and `IQueryHandler<TQuery, TResponse>` live in `Api/Common/Cqrs/`; every handler is registered explicitly in `Features/<Resource>/<Resource>Handlers.cs`.
- A command handler calls `IUnitOfWork.SaveChangesAsync` exactly once, last (`EfUnitOfWork`, one SQLite transaction); a query handler never injects it.
- **Commands** go through repositories and the Unit of Work and load aggregates.
- **Queries** never change state. Their handlers depend on interfaces too: the repository (`GetByIdAsync`, `GetAllAsync`) or a dedicated read interface such as `IDailyReportReader`. The EF Core implementations read with `AsNoTracking()` and `Select` straight into DTOs, and `GetDailyReport` never materialises entities. Handlers never see `DbContext`, so they are unit-testable with fakes and do not change when the store changes.
- No MediatR: handlers implement our own `ICommandHandler<TCommand, TResult>` / `IQueryHandler<TQuery, TResult>` and are registered explicitly.
- **Swapping the store changes no slice** (Sprint 2 rule). Therefore:
  - repository interfaces are `async` with a `CancellationToken` from Sprint 1;
  - a missing item is always reported the same way, as `Result<T>` with `NotFound` (never `null`, never an exception), and adding a duplicate `Id` returns a `Conflict`;
  - `IUnitOfWork` also exposes `Reset()` so a command can discard tracked state before its single permitted retry after a concurrency conflict.

### 8.2 Solution layout

```text
campus-canteen/
├── frontend/                           # Angular 22 + Tailwind UI for phones and desktops, zoneless, routed (D30, D32, D33, D43, §8.5)
│   ├── src/app/core/api/               # one HTTP service per API resource (carts-api: routes 35, 36); api-error.ts maps error codes to messages
│   ├── src/app/core/models/            # TypeScript shapes of the API's requests and responses (§7)
│   ├── src/app/app.routes.ts           # the page map: one area per role, lazy pages (§8.5); app.config.ts: router, HTTP, view transitions
│   ├── src/app/core/auth/              # access.ts: each role's area and sign-in page, the area guards, the 401 interceptor (D42)
│   ├── src/app/core/state/             # CartStore (one menu day and its pickup window, kept across pages, read from and saved to
│   │                                   #   the API, D60; a change of a placed order in sessionStorage, D57), ThemeStore (light, dark or the device, D43), SessionStore (who is signed in, as
│   │                                   #   GET /auth/me said; memory only), CanteenClockStore (the API's settings and the countdown to
│   │                                   #   today's cutoff, D31), RailStore (the staff rail shown or folded to its strip, item 10),
│   │                                   #   AllergenFilterStore (avoided allergens, kept on the account and saved to it since D68, a copy in localStorage
│   │                                   #   `cc.avoidedAllergens`, cleared on sign-out or a 401 from GET /auth/me, D49),
│   │                                   #   WalletStore (the student's balance for the ticket's Pay with, D66),
│   │                                   #   LanguageStore (the language chosen, read before the app starts; D57) and plural.ts
│   ├── src/locale/                     # messages.ro.json and messages.fr.json: the Romanian and French translations (D57)
│   ├── src/flags/                      # ro.svg, en.svg, fr.svg: the language switch's flags, served at /flags/ (D57)
│   ├── scripts/check-i18n.mjs          # npm run i18n:check: fails on a text with no Romanian or French translation (CI)
│   ├── scripts/coverage-summary.mjs    # the specs' coverage as a Markdown table on a CI run's summary page (after npm test)
│   ├── src/app/core/time/              # canteen-time.ts: the canteen's day from the API (D31), date helpers
│   ├── src/app/core/export/            # csv.ts: a staff table as a CSV file built in the browser (D51)
│   ├── src/app/features/               # auth (the sign-in, register and forgot password pages), shell (student and staff shells, the account
│   │                                   #   card, change password, the theme switch, the skip link), menu (the serving line), cart (the ticket), week, confirmation (the order page), orders, wallet, me (with
│   │                                   #   Download my data and Delete my account), profile (the name form, the staff profile page, D68),
│   │                                   #   manage (the manager's Today, Menus, Dishes, Forecast and Reports), counter (the counter's page, its QR scanner and the wallet desk), admin (the staff accounts and students pages)
│   ├── src/app/shared/                 # icon; ui/: the D43 base components (button, field, chip, pan, window slot, dialog) and food colours,
│   │                                   #   the table pattern, Export CSV and the motion helpers (D51), focus.ts (the focus after a page or a control changes, Sprint 7 item 5),
│   │                                   #   the language switch, the ron pipe and the
│   │                                   #   allergens' names (D57), passwords.ts (the confirm field's message, REMEMBER_PASSWORD), qr.ts and cc-qr-code (the ticket's
│   │                                   #   QR code, the camera and the decoder, D64); ui/charts/: cc-chart over
│   │                                   #   ECharts (the one file that loads it), the chart theme from the tokens, the option builders, cc-kpi
│   ├── src/app/**/*.spec.ts            # Vitest specs next to the code (frontend-testing skill); src/styles.contrast.spec.ts checks the tokens
│   ├── src/testing/api-fakes.ts        # builders for API records, shared by the specs
│   ├── src/testing/dom.ts              # words(), cellWords() and the fake SAVE_FILE (recordSaves, csvLines) for specs
│   ├── src/testing/cart.ts             # answerCart(), loadCart(): the cart's GET answered, a cart loaded without a save waiting (D60)
│   ├── src/testing/setup.ts            # runs before every spec file: an empty sessionStorage (the cart's, D57)
│   ├── e2e/                            # Playwright end-to-end flows (accessibility, accounts, admin, allergen-filter, change-order, counter, languages, navigation, passwords,
│   │                                   #   publisher, qr-ticket, saved-cart, student-ordering, wallet), support/api.ts, auth.ts, totp.ts,
│   │                                   #   nav.ts, a11y.ts (the axe scan, WCAG 2.2 AA, Sprint 7 item 5), download.ts, camera.ts (the stand-in
│   │                                   #   camera and the ticket's QR code, D64), global-teardown.ts
│   ├── e2e-late/                       # the late run's flows (playwright.late.config.ts, an API with a 23:59 cutoff): rate-a-dish (Sprint 8 item 5)
│   ├── src/styles.css                  # Tailwind entry, the two bundled fonts, the focus ring, the ticket's perforation, reduced motion
│   ├── eslint.config.mjs               # ESLint: angular-eslint (TypeScript, templates, accessibility) and typescript-eslint, `npm run lint` (D69)
│   ├── tailwind.config.js              # the D43 tokens: every colour a CSS variable of src/styles.css, radii, the lift shadow, fonts (§8.5)
│   ├── proxy.conf.json                 # dev server: /api → http://localhost:5080
│   ├── playwright.config.ts            # end-to-end runner (the spec runner is angular.json's test target)
│   └── package.json                    # scripts (start, build, test, e2e) and dependencies; package-lock.json pins them
├── src/
│   ├── CampusCanteen.Api/              # minimal API host, DI, appsettings, error mapping
│   │   ├── Common/                     # ErrorHttpMapping, RequestErrors, CanteenOptions, CanteenClock, HttpsSetup (HTTPS outside Development, D69); Cqrs/ handler interfaces;
│   │   │                               #   Auth/ (AuthSetup: the cookie, Policies: who may call a route, AccountClaims, IdentityPasswordHasher, TotpCodes: R17, SessionCheck: R18; D42; SignInThrottle: R30, D62;
│   │   │                               #   RandomVerificationCodes: R24); Email/ (EmailOptions, EmailSetup, PickupFolderMailbox: D53; SmtpEmailSender on MailKit, MimeMessageFactory: D55; GmailApiEmailSender: D56; EmailText: the language picked and HTML encoding every email shares, D63);
│   │   │                               #   Payments/ (PaymentOptions, PaymentSetup; StripePaymentProvider on Stripe.net, FakePaymentProvider, NoPaymentProvider; StripeEventReader: the signature and what a signed event says; D67)
│   │   └── Features/                   # one folder per vertical slice
│   │       ├── MenuItems/
│   │       │   ├── MenuItemsEndpoints.cs      # MapGroup("/menu-items") inside the /api/v1 group, calls each slice's Map
│   │       │   ├── MenuItemsHandlers.cs       # AddMenuItemsHandlers(): one AddScoped per handler
│   │       │   ├── CreateMenuItem/            # CreateMenuItemEndpoint.cs, …Request.cs, …Command.cs (or …Query.cs), …Handler.cs, …Response.cs
│   │       │   ├── GetMenuItemById/
│   │       │   ├── GetMenuItems/
│   │       │   ├── UpdateMenuItem/
│   │       │   └── DeleteMenuItem/
│   │       ├── DailyMenus/
│   │       │   ├── DailyMenusEndpoints.cs
│   │       │   ├── Shared/                    # MenuEntryRequest/Response, PickupSlotRequest/Response
│   │       │   ├── PublishDailyMenu/
│   │       │   ├── GetDailyMenuById/
│   │       │   ├── GetDailyMenus/
│   │       │   ├── GetDailyMenu/
│   │       │   ├── UpdateDailyMenu/
│   │       │   └── DeleteDailyMenu/
│   │       ├── Orders/                 # PlaceOrder (+ OrderConfirmationEmail, D63), UpdateOrder (UC-20, R20), CancelOrder, MarkPickedUp, MarkNoShow, UndoOrderMark (UC-29, R27), RateOrderDishes (UC-31, R31, D65), GetMyOrders, GetDayOrders (UC-19), Shared/OrderedDishes (the dish check PlaceOrder and UpdateOrder share)
│   │       ├── Carts/                  # GetCart, SaveCart (UC-25, UC-26, R28, D60): the signed-in student's cart of one menu date
│   │       ├── Reports/                # GetDailyReport, GetPeriodReport, Shared/TakingsResponse (the takings both give, D66)
│   │       ├── Wallets/                # GetMyWallet (UC-32), TopUpWallet (UC-33), PayOutWallet (UC-34), StartCardTopUp and ConfirmCardTopUp (UC-35, R35; D67), Shared/WalletStudent (the counter's lookup by email, R34; D66)
│   │       ├── Canteen/GetCanteenSettings/   # the canteen's cutoff, today and time now, for the frontend (D31)
│   │       ├── Forecast/               # GetDemandForecast, GetForecastAccuracy (D52), GetForecastLog (the log as CSV, D51)
│   │       ├── Accounts/               # SendRegistrationCode, VerifyRegistration (D53), SeedAccounts (the Accounts:Seed staff at startup; in Development from `.dev-accounts.json`, `DevAccountsFile`, D69), GetStaffAccounts, CreateStaffAccount, UpdateStaffAccount (R18), ResetStaffPassword, ChangePassword (R26, D58), SendPasswordResetCode (+ PasswordResetCodeEmail), ResetPassword (R25, D58), Shared/AccountResponse, StaffAccountResponse (D42), SignedInAccount (the stamp for the cookie, D58), CodeEmail (how a code's email is written, sign-up and reset), TypedCode (whether a typed code is the emailed one);
│   │       │                           #   SendRegistrationCode, VerifyRegistration, Shared/StudentSignUpOptions (R23, R24, D53);
│   │       │                           #   GetMyProfile, UpdateMyProfile (R36), GetMyData, DeleteMyAccount (R37), GetStudentAccounts, UpdateStudentAccount (R18), Shared/ProfileResponse, StudentAccountResponse (D68)
│   │       ├── Auth/                   # SignIn, SignOut (endpoint only), GetMe (D42)
│   │       └── Dev/                    # Development only: DevMailEndpoints, the last sign-up code (D53); DevCheckoutEndpoints, the fake provider's checkout page (D67)
│   ├── CampusCanteen.Domain/           # no ASP.NET, no EF Core
│   │   ├── Common/                     # Result<T>, Error, ErrorType, ConcurrencyErrors, ResultList, IUnitOfWork, IEmailSender + EmailMessage + EmailErrors (D53)
│   │   ├── MenuItems/                  # MenuItem, Price, Allergens, AllergenList (R22), IMenuItemRepository, MenuItemErrors
│   │   ├── DailyMenus/                 # DailyMenu, DailyMenuEntry, PickupSlot, PickupWindow, IDailyMenuRepository, IDailyReportReader, IPeriodReportReader, ReportErrors, SoldOutRefusal, ISoldOutLog (R19, D47)
│   │   ├── Orders/                     # Order, OrderLine, OrderStatus, OrderPayment and NewOrder (D66), IOrderRepository, IStudentOrdersReader (Sprint 3), IDayOrdersReader (UC-19, Sprint 5)
│   │   ├── Carts/                      # Cart, CartLine, CartErrors, ICartRepository (R28, D60)
│   │   ├── Ratings/                    # DishRating, NewDishRating, DishRatingErrors, IDishRatingRepository (R31, D65)
│   │   ├── Wallets/                    # Wallet, WalletEntry, WalletEntryKind, WalletErrors, IWalletRepository (R33, D66), TopUpRange (R34, R35), IPaymentProvider and PaymentErrors (the card payments' port, D67), IWalletHistoryReader and ITakingsReader (the read side of routes 43, 17 and 30)
│   │   └── Accounts/                   # Account, AccountRole, AccountErrors, IAccountRepository, IPasswordHasher (Sprint 5, D42); PendingRegistration (+ NewRegistration, what one starts from, F5), VerificationPolicy,
│   │                                   #   IPendingRegistrationRepository, IVerificationCodeGenerator (R24, D53); EmailedCode (an emailed code's rules), PendingPasswordReset, IPendingPasswordResetRepository (R25, D58);
│   │                                   #   ProfileChange (R36) and IStudentAccountsReader (the administrator's students, D68)
│   ├── CampusCanteen.Infrastructure/
│   │   ├── DependencyInjection.cs      # AddInfrastructure(services, configuration), MigrateDatabase()
│   │   └── Persistence/                # CampusCanteenDbContext, Configurations/, Migrations/ (M1's, D23), Repositories/Ef*Repository and Ef*Reader, Queries/DemandQueries (D6; TurnedAway, D47) and ReportQueries (the day and period reports' shared counts, F4), EfDemandSeriesSource and EfDishDemandSource (D45), EfForecastLogReader (the log's CSV, D51), EfUnitOfWork, EfForecastLog (D37), EfSoldOutLog (R19, D47)
│   └── CampusCanteen.Forecasting/      # IDemandForecaster, IDemandSeriesSource, IDishDemandSource and DishShares (D45), WorkingDayCalendar, ForecastPlan, shared Backtest (Evaluate and D52), SsaDemandForecaster (ML.NET), baseline and fake forecasters, ForecastErrors, IForecastLog and IForecastLogReader, HostInfo
├── tools/
│   ├── CampusCanteen.Seed/             # SYNTHETIC order history through the domain (Program, SeedOptions, SeedCalendar, SyntheticDemand, SyntheticRatings, Seeder)
│   └── CampusCanteen.Evaluate/         # rolling backtest: SSA vs baseline MAE by week and weekday (Program, EvaluateOptions, Report; shared Backtest is in Forecasting)
├── tests/                              # tests are grouped by project; source folders are mirrored where applicable
│   ├── CampusCanteen.Domain.Tests/             # aggregates and value objects
│   ├── CampusCanteen.Api.Tests/                # handlers with hand-written fakes (Features/... mirrored)
│   ├── CampusCanteen.Api.IntegrationTests/     # WebApplicationFactory<Program> + in-memory SQLite; Persistence/, Common/Email/ and Common/Payments/: each repository, email and payment adapter on its own (F7, D67)
│   ├── CampusCanteen.Forecasting.Tests/        # calendar, plan and series, baseline, fake, errors, dish shares, shared backtest
│   ├── CampusCanteen.Tools.Tests/              # Seed/Evaluate option parsing, SYNTHETIC regime behavior, SYNTHETIC ratings and Evaluate's printed report
│   └── Shared/TestClock.cs                     # the one TestClock, linked into test projects that use time
├── .claude/skills/                     # our nine skills (§13): cqrs, efcore-sqlite-repositories, unit-testing, integration-testing,
│                                       #   postman-newman, angular-frontend, frontend-testing, ml-forecasting, code-review;
│                                       #   and three vendor copies: frontend-design (Anthropic's, Apache 2.0),
│                                       #   impeccable (Apache 2.0, without its scripts/) and ux-designer (MIT)
├── postman/                            # collection + environment
├── coverage/                           # local coverage output, gitignored (D46): raw/, report/ (§17), ci/
├── docs/adr/                           # one architecture decision record per decision in §15 (NNN-title.md, NNN = the D number)
├── docs/plans/                         # step plans for work larger than one PR: local, gitignored (D48)
├── docs/demo-guide.md                  # how to run and present the app live (open, close, the demo in order)
├── PRODUCT.md                          # the product record design work reads (impeccable skill, D43)
├── DESIGN.md                           # the built design: tokens, type, components, do's and don'ts (D43, A5)
├── .impeccable/surfaces/app.md         # the UI's direction contract (D43), read by design work, never shipped
├── PROMPTS.md                          # log of skill changes and lessons from skill runs (D26)
├── THIRD-PARTY-NOTICES.md              # licence of the redistributed Intel OpenMP runtime (D40)
├── REVIEW.md                           # code-review skill output, one entry per sprint end (D26)
└── .github/workflows/ci.yml           # build, style, clock check, tests + 100 % coverage gate, Newman (§13)
```

**File naming:** every file in a slice folder starts with the slice name (`CreateMenuItemEndpoint.cs`, `CreateMenuItemRequest.cs`, …), so class names are unique across the solution and tests can mirror them (`CreateMenuItemHandlerTests`). Each slice exposes `public static void Map(RouteGroupBuilder group)`; `<Resource>Endpoints.cs` already calls every slice, so a slice owner only edits their own folder.

**Status:** Sprint 1 is implemented: the domain of all three aggregates, the in-memory repositories, the 10 CRUD slices plus `GetDailyMenu` (by date), and the Postman collection. Sprint 2 turned every slice into a command or query with a hand-written handler (`cqrs` skill) and moved storage to EF Core + SQLite behind the same interfaces (`efcore-sqlite-repositories` skill; the Sprint 1 in-memory store is gone). The nested entry/slot DTOs shared by the DailyMenus slices live in `Features/DailyMenus/Shared/`; `Api/Common/` holds the error mapping (`ErrorHttpMapping` for domain errors, `RequestErrors` for HTTP-layer errors), `CanteenOptions` and `CanteenClock` (the canteen's "today" in `Canteen:TimeZone`, from `TimeProvider`). `CampusCanteen.Forecasting`, `tools/` and `tests/` are created in the sprint that needs them.

The domain lives in its own **project** (`CampusCanteen.Domain`, one folder per aggregate), so the compiler enforces "the domain does not depend on ASP.NET" (Sprint 1). Each repository interface sits next to its aggregate, for example `src/CampusCanteen.Domain/MenuItems/IMenuItemRepository.cs`.

`CampusCanteen.Forecasting` is a separate project on purpose: the API and the Evaluate tool both reference it, so **the series, calendar, forecasters and rolling-origin backtest are defined once** and both consumers evaluate the same forecasts.

### 8.3 AI as a swappable port

```mermaid
flowchart LR
    EP["GET /api/v1/menu/forecast"] --> H["GetDemandForecast handler"]
    H --> P{{"IDemandForecaster"}}
    P --> ML["SsaDemandForecaster<br/>fits SSA on the current series, per request"]
    P --> FK["FakeDemandForecaster<br/>deterministic, for tests"]
    P --> BL["SeasonalNaiveForecaster<br/>same weekday last week"]
    H -.->|too little history, or ML.NET fails| BL
```

The implementation is chosen from `appsettings.json` (`Ai:Provider = MlNet | Baseline | Fake`). SSA is fitted on the current daily series inside each request (about 1 ms, Spike A), so the forecast always starts from today's data and there is no model file to go stale (D36). If SSA cannot answer (20 working days of history or fewer, D35, or ML.NET does not load), the handler falls back to the baseline and says so in the response (`"mode": "baseline"`). The manager-only accuracy query (§10.9) uses the same series and forecasters, and shares its rolling-origin backtest with Evaluate. The `ml-forecasting` skill holds the details.

### 8.4 Project dependencies

```mermaid
flowchart TB
    API["CampusCanteen.Api"] --> DOM["CampusCanteen.Domain"]
    API --> INF["CampusCanteen.Infrastructure"]
    API --> FC["CampusCanteen.Forecasting"]
    FC --> DOM
    INF --> DOM
    INF --> FC
    SEED["tools/Seed"] --> INF
    EVAL["tools/Evaluate"] --> FC
    EVAL --> INF
```

`Domain` depends on nothing of ours; `Forecasting` only on `Domain`, for the one `Result` type (no ASP.NET, no EF Core in either). `Forecasting` defines the `IDemandSeriesSource` port (the daily series); `Infrastructure` implements it with the same EF Core query that feeds `GetDailyReport` (`Persistence/Queries/DemandQueries.CountedLines`, D6), so the forecast and the report always count portions the same way.

---

### 8.5 Frontend (D30, D43)

An Angular application for phones (from 360 px), tablets and desktops in `frontend/`, served in development by `ng serve` with a proxy that sends `/api` to the API on `http://localhost:5080`. It calls only the `/api/v1` routes of §7 and adds **no rule of its own**: the cutoff and the portions left are shown as hints, but the API decides, and every refusal is shown from its error `code` (`core/api/api-error.ts`, falling back to the `detail` of the `ProblemDetails`).

**Pages and areas (Sprint 5 steps A2 and B3).** The router (`app.routes.ts`, every page lazy) gives each role of D42 an area, and each area is **guarded** for its role (`core/auth/access.ts`): nobody signed in goes to that area's sign-in page, remembering the page asked for (`?next=`), and another role goes to its own area. The guards only steer the UI; the API still refuses what the account may not do (R16).

| URL | Page | Area |
| --- | --- | --- |
| `/`, `/?day=yyyy-MM-dd` | the menu as the serving line (A3): the published days as chips, the cutoff line (a countdown on the day itself), search, the allergen filter (*Hide dishes with…*, D49: 14 allergens as checkboxes, remembered in `localStorage` `cc.avoidedAllergens` across days and reloads and cleared on sign-out or when the app finds nobody signed in; dishes with no allergens listed stay shown), the chosen day's dishes as pans grouped by category (soup, main, side, dessert, then any other) with the portions left; on a desktop the ticket is the side panel, where the order is placed; below 1024 px a ticket bar above the bottom bar opens `/ticket`. `?day=` chooses the day (the week page's links) | Student |
| `/week` | the next published menus (D11, two weeks ahead): per day open or closed, its dishes by category with the portions left or *Sold out*, and a link to order (or see) that day on the menu | Student |
| `/ticket` | the ticket as a page (the phone's place to order): the cart's dishes (kept by `CartStore` across pages), the cutoff with its countdown, the cart day's pickup windows with the API's live numbers, *Place pre-order*; below 1024 px the chosen window, the total and *Place pre-order* are pinned in a bar above the bottom bar, so the action stays in thumb reach below a long list of windows | Student |
| `/orders`, `/orders/:id` | My orders; one order as the ticket's stub with its dishes and, while it waits to be picked up, a QR code of its id for the counter (D64); once picked up, while the API says it can be rated (`canRate`), *How was it?*: a thumbs up and a thumbs down per dish (`aria-pressed` from `liked`), each press saved at once with route 42 and said in a live region, the API's refusal shown (R31, D65, RT2); where placing an order lands, and after a change `?changed=1` (found among the student's orders, since the API has no route for one order, D24) | Student |
| `/wallet` | the student's wallet (UC-32, D66): the balance, *Top up by card* (UC-35, R35: an amount, then the browser leaves for the checkout page the API opened, a cart change still waiting saved first; back with `?topUp=done` or `cancelled` the page says which, takes it off the address and, after *done*, reads the balance again every 2 s, at most 5 times, until it moves), and its history newest first as a table of what moved and when with the signed amount, a top-up by card told from one at the counter, a charge or refund linking its order, a page of the API's at a time (*Newer*, *Older*); no wallet yet is 0 and no entries. Reached from the top bar, and from Me on a phone | Student |
| `/me` | the profile (D68, step P2): the account and *Sign out*, My orders and Wallet links, the name (the email shown, never changed), the allergens hidden on the menu (the menu's own filter, kept on the account), *Change password* (R26, PW3), theme, language (saved to the account, with which language the emails come in), *Download my data* and *Delete my account* (R37) | Student |
| `/manage` | Today (A4; a dashboard since UI2, D51): today's report as KPI tiles, the status split of the portions cooked, portions per dish and each pickup window's bookings as charts with their numbers in tables (the window now marked; each chart's form chosen with *Show as*, D54), the sold-out dishes and the portions turned away (R19), the time left to order; refreshes itself every minute, and on *Refresh* | Manager |
| `/manage/menus` | publish a menu: date, the active dishes by category, portions, places per window, the forecast's hint for the date | Manager |
| `/manage/dishes` | every dish, active or not: add, edit, deactivate or reactivate, delete (asked twice) | Manager |
| `/manage/forecast` | the next 5 working days' forecast as columns with the likely range as whiskers and as a table, each published menu's share per dish as one table of dishes by day (D45), both exported as CSV (UI3, D51), the forecaster and the history it read (R10); then how accurate it has been one working day ahead (FA2, D52): the errors as tiles and in words, ordered against forecast as a line chart and a table, exported as CSV; each chart's form chosen with *Show as* (D54) | Manager |
| `/manage/reports` | the day report of any date with a menu, today's when it opens: KPI tiles, each dish as a stacked bar with a sortable table, the windows as columns with a table, both tables exported as CSV (UI3, D51); *Period* (RP2): totals, the days as a line chart and a table, the dishes as a table ending with *Liked* (the share of thumbs up and of how many ratings, a dash when none, R31, D65), both exported; each chart's form chosen with *Show as* (D54) | Manager |
| `/counter` | today's orders by pickup window, to mark each picked up or a no-show, or undo a mark, and *Scan ticket* to find an order by its QR code (UC-06, UC-07, UC-19, UC-29, UC-30; Sprint 5 C2, Sprint 7), each order's payment, and *Top up* and *Pay out* for a student's wallet (UC-33, UC-34); refreshes itself every 30 seconds while seen (CR1), and on *Refresh* | Counter staff |
| `/admin` | the staff accounts: add one, switch between manager and counter staff, deactivate and reactivate (R18, B4b), *Reset password* (R26, PW3); the forecast log downloaded as CSV for chosen days (EX2, D51) | Administrator |
| `/admin/students` | the students (D68, P2): the API's pages of 20, searched in the name or email, deactivate and reactivate (R18) | Administrator |
| `/manage/profile`, `/counter/profile`, `/admin/profile` | the staff profile (D68, P2), last in each area's rail: the name, the language saved to the account, *Change password* | Manager, counter staff, administrator |
| `/sign-in`, `/register` | the students' sign-in (links to register and to the staff page); register in two steps (D53): the details (name, a university email, password and *Confirm password*, Sprint 6 item 10) send a code (route 32), then *Check your email* takes the 6-digit code (route 33), with *Send a new code* and *Change details*; the account made, the page signs in and opens the menu. Which domains are allowed and when a new code may be sent are the API's answers, shown as it gives them. Outside the shells; someone signed in goes to their area | Signed out |
| `/forgot-password` | a student's forgotten password in two steps (R25, PW3): the email sends a code (route 37, in the page's language), and since the API answers the same for every email, the page says only that a code is on its way *if* the email has a student account; then the code, *New password* and *Confirm password* (route 38), with *Send a new code* and *Change email*; done, the student sign-in page says *Your password is changed. Sign in with the new one.* (`?reason=reset`). Linked as *Forgot your password?* from the student sign-in page only; staff ask the administrator, which the page says | Signed out |
| `/staff/sign-in` | the manager's and counter staff's sign-in, to `/manage` or `/counter` | Signed out |
| `/admin/sign-in` | the administrator's sign-in with email, password and the 6-digit authenticator code (R17; hidden like the password, with its own *Show code*), to `/admin` | Signed out |
| anything else | goes to `/` | – |

- **Student shell:** a top bar with the mark, today's date and the countdown to today's cutoff (*Order today by 10:00, 1 h 5 min left*, shortened to *1 h 5 min left* below 1280 px, a `timer`; *Today closed at 10:00* after it). The countdown starts from the API's `nowLocal` and adds only the time elapsed since that answer (`CanteenClockStore`, D31); at zero it asks the API again, which then says today is closed. On a phone a bottom bar of four places (Menu, Week, Ticket, Me; My orders is in Me), on a tablet or desktop the same places plus My orders in the top bar. The ticket's count shows on Ticket.
- **Staff shell** (manager, counter staff, administrator): a side rail from 1024 px; narrower, a top bar whose *Menu* button slides the rail in over the page and the backdrop fades in (slid out again by any of its links, the current page's too, Escape or a tap beside it); while it is open the page behind it is `inert`, closing it gives the focus back to *Menu*, and an Escape pressed inside a dialog opened from the rail closes only the dialog (Sprint 7 item 5). The rail's foot holds the signed-in account with *Sign out* and *Change password*, which opens the change password form in a dialog (R26, PW3), the theme, the language (D57) and *Hide menu* (item 10, RL1), which folds the rail to a 56 px strip of the pages' icons, the current page still filled, each icon's name beside it on hover and keyboard focus (the pointer can move onto the name, and Escape puts it away, WCAG 1.4.13); the strip's *Show menu*, at its top, brings the whole rail back. Folding, the texts fade before the column narrows; unfolding, the column widens before they fade in (none of it under reduced motion). The choice is remembered on the device (`RailStore`, `localStorage` `cc.rail`); the drawer below 1024 px always holds the whole rail.
- **Languages (D57, Sprint 7 item 1):** the UI speaks Romanian, English or French. `main.ts` picks the language before the app starts: the one chosen (`localStorage` `cc.language`), else the first of the browser's languages that is one of the three, else English; it fetches that language's translations (`/locale/messages.<language>.json`, copied there from `src/locale/` by the build; English is the source and needs none) and loads them with `loadTranslations`, sets `LOCALE_ID` (`ro`, `en-GB`, `fr`) and `<html lang>`, and only then imports the app, since texts outside templates (error messages, navigation, page titles) are read when their module loads. A file that cannot be read starts the app in English. The switch (*Română*, *English*, *Français*, each named in its own language and marked with its `lang`, after its flag: Romania, the United Kingdom, France, drawn SVG files in `src/flags/`, decoration hidden from screen readers, never emoji, which Windows shows as two letters) is on the three sign-in pages and the register page, in Me, on the staff profile and at the foot of the staff rail; choosing another language stores it and **reloads** the page; signed in, it first saves the language to the account (D68), so the emails follow it on every device (a failed save does not stop the switch). The cart survives the reload: a new order's cart is the API's (D60; the switch first sends a change still waiting to be saved), and a change of order in progress (R20) and the cart's day are kept in this tab's `sessionStorage` (`cc.cart`) and read back at start; signing out forgets them, and closing the tab forgets the change. Dates follow the language (*Wed 11 Nov*, *mie., 11 nov.*, *mer. 11 nov.*); every RON amount is the language's number then *RON* (`ron` pipe: *12.50 RON*, *12,50 RON*); the countdown's units are the same in all three, each joined to its number by a no-break space; a count in code takes the language's plural forms (`plural`, Romanian's *1 preparat*, *2 preparate*, *20 de preparate*). Every text is marked with a fixed id (`i18n="@@area.page.what"`, `` $localize`:@@id:…` ``), so rewording the English leaves its translations visibly stale instead of silently lost; `npm run i18n:check` (in CI) fails on an id with no Romanian or French translation, or whose placeholders differ from the English. The register page asks for the sign-up code in the app's language (`language` on route 32), so the email's subject, text and HTML are in it (`SignUpCodeEmail`; Romanian with *tu*, French with *vous*); the forgotten password's page does the same (route 37), and the ticket places an order with it (route 12), so the order's confirmation is in it too (D63). **Translated so far:** the shells and navigation, the sign-in and register pages, the student's whole area (the menu with its hero band and pans, the ticket, This week, the order page, My orders, Me), the 14 allergens' names (`ALLERGEN_NAMES`; the API's values stay the keys), the pickup windows' places, the counter (its statuses, messages and its export's headers and values), the administrator's page (staff accounts with one whole sentence per role, the forecast log, the staff export), *Export CSV*, the charts' *Show as* control and the words the chart builders add (legend names such as *Capacity* and *Likely range*, *Full*, and the summaries read by screen readers), every error code's message, the cutoff lines and the page titles, and the manager's Today, Dishes (the allergen picker's chips too) and Menus pages (publishing, Published menus, the menu editor, the copy form) and the day report, their exports' headers and values with them, and Forecast (its accuracy too), the period report and the Reports page, with their exports' headers. The KPI tiles' numbers and the accuracy's errors follow the language too (*6,3* in Romanian and French). Two messages of the UI's own carry the API's numbers, read from its `detail`, so no limit is written in the UI: `Forecast.NotEnoughHistory` (*It needs at least 10 working days with orders; so far: 3.*) and `Report.PeriodTooLong` (*at most 92 days*); a detail whose numbers cannot be read is shown as it is. The language and theme switches wrap onto a second line where three equal columns would not fit (the staff rail). The API's own `detail` texts and what people typed stay as they are, a dish's category among them (the manager types it), except that the four categories the canteen starts with, exactly *Soup*, *Main*, *Side* or *Dessert* (case and spaces ignored), are shown in the language (`categoryLabel`: *Ciorbă / supă*, *Fel principal*, *Garnitură*, *Desert*; *Soupe*, *Plat principal*, *Accompagnement*, *Dessert*) wherever a category shows; the data, the API and the CSV exports keep the typed word, and the colour still comes from it (*Main course* stays as typed).
- **Wayfinding:** the current place is marked (`aria-current="page"`) in every navigation, each page sets the document title (*Menu | CampusCanteen*), back and forward work, and the bars never cover what is focused (`scroll-padding`). *Skip to content* is the first stop of both shells (`cc-skip-link`; it moves the focus itself, since a bare `#content` leaves the page under `<base href="/">`), and a new page takes the focus on its `h1` (`followNavigation` in `shared/ui/focus.ts`, called by the root component; not on the first load, not when only the query changes), so a screen reader says where it is. Pages cross-fade with the View Transitions API, skipped under reduced motion.

| Area | What it does | Slices it calls |
| --- | --- | --- |
| **Student** (`/`, `/week`, `/ticket`, `/orders`, `/wallet`, `/me`) | Lists the published menus from the canteen's today to 14 days ahead (D11), today marked *closed* after the cutoff, with a countdown to today's cutoff from the API's time; the menu opens on a **hero band** (UI5, D51): the day, a ring that drains toward today's cutoff from the API's clock with the countdown beside it (a later day: its cutoff; a closed day: its state), and the portions left across the menu, counting up, as one bar split by category with each category's number in words and the sold-out dishes counted; the chosen day's dishes as the serving line (pans grouped by category, with the portions left, the fill easing in when a pan arrives and to its new level when it changes; each pan with the dish's description, one line with *More* for a longer one, and its allergens in words, or *No allergens listed* when the canteen entered none, D49), search and an allergen filter on the day's menu (*Hide dishes with…*, the 14 allergens as checkboxes, **kept on the account** (D68: read once per sign-in by the student shell, each change saved to it in order, so the filter is the same on every device; a change made while the account is being read wins and is saved) with a copy in `localStorage` `cc.avoidedAllergens`, shown at once on a reload and kept when the account cannot be read or saved, cleared on sign-out or when the app finds nobody signed in, so the next person on a shared computer never sees it; dishes with no allergens listed are never hidden, hero counts stay about the whole menu and dishes already in the cart stay on the ticket); once above the serving line the note *Allergens are entered by the canteen. If you have an allergy, check at the counter.* (D49: the UI never says a dish is safe); the week page as one table (UI4): a column per published day with its state and a link to order or see it, a row per dish with the portions left that day, *Sold out*, or a dash when it is not on that menu; the cart as the **ticket** that never holds more than the portions left, nor more of a dish than one order's share (R29: the menu's `maxPerOrder`; the pan's button then reads *At most 2 per order* and the ticket's line says *One order takes at most 2 of this dish.*), with the pickup window chosen from the menu's slots in a timetable column with the places left, full ones disabled (R3); the order confirmation as the ticket's stub, with its dishes and, while the order waits to be picked up, a QR code of its id with *Show this code at the counter* (D64; drawn in the browser, dark on white in both themes, named *QR code of order #…* for screen readers), which prints (slides out of the counter) when the page opens straight from placing (`?placed=1`) or changing (`?changed=1`) the order; **My orders** as a table (day, pickup window, dishes, status; UI4) with *Change order* and *Cancel order* until the cutoff (R20, R2). *Change order* (also on the order's page) opens `/?day=<date>&change=<id>`: the order's dishes in the ticket and its window chosen, its own portions and its place counted as available to it (hints from the API's numbers), *Save changes* instead of *Place pre-order* and *Discard changes*, which leaves the order as it was. **The cart is kept in the API** (D60, R28): when a day opens, the ticket reads that day's saved cart (route 35), its dishes matched to the day's menu (a dish no longer on it is left out) and its window kept when it still has a place; each change the student makes (a dish, a window) saves the whole cart about half a second after the last one (route 36), one save at a time, and taking the last dish off deletes it. So the cart is there again after signing out and in, or on another device. Signing out, and the language switch's reload, first send a change still waiting; signing out then forgets the cart in the browser, never in the API. A failed read or save says so on the ticket and the cart stays as it is in the browser (the next change saves again). A change of a placed order is never saved there: it stays in the tab's `sessionStorage` (D57). Placing the order deletes the day's cart in the API (R28). **Paying (R32, R33, D66):** the ticket's *Pay with* offers *My wallet*, with the balance left after the order, or *At the counter* (the default); the wallet is disabled, with the reason, while the API's balance cannot pay the total or was not read, and *Place pre-order* waits if dishes added later make the chosen wallet too small. A change keeps the order's method and its kept dishes' prices, and says what saving charges or gives back. The order's page says how it is paid and its total; a cancelled wallet order says its money went back. The *Wallet* page shows the balance and its history. All hints: the API decides, and `Wallet.InsufficientFunds` is shown with both amounts. **Me is the profile (D68, P2):** the name (saved alone, the length limit in the API's words under the field; the account card shows it at once) beside the email, which never changes; the allergen filter itself, the same choice as the menu's; the language switch, which signed in also saves the language to the account (only `language`, R36; pressing the language already shown saves it without a reload), with a line saying which language the emails come in (*the language of the page you are on* while none is stored); *Download my data* (route 51, fetched with the cookie and saved under the API's file name, a refusal said in place); *Delete my account* (route 52): a dialog asks for the current password; a wrong one is said under the field, `Account.HasOrderToCollect` (with a link to My orders) and `Account.WalletNotEmpty` in the dialog, which stays open; once deleted the session is forgotten and the student sign-in page says *Your account is deleted. Your orders stay in the canteen’s records without your name.* (`?reason=deleted`). Staff have the same name and language on their own **Profile** page in the rail, with *Change password* | `GetCanteenSettings`, `GetDailyMenus`, `GetMenuItems`, `PlaceOrder`, `UpdateOrder`, `GetMyOrders`, `CancelOrder`, `RateOrderDishes`, `GetCart`, `SaveCart`, `GetMyWallet`, `GetMyProfile`, `UpdateMyProfile`, `GetMyData`, `DeleteMyAccount` |
| **Administrator** (`/admin`, `/admin/students`) | Lists the canteen's staff accounts, active or not, with how many are active, as one table at every width (UI4; on a phone it scrolls sideways with the name in view, and an email never breaks; from 1024 px a row's actions wrap when they do not fit, so none is out of view), with *Export CSV* (name, email, role, status; no date in the file name). Adds a manager or counter staff account (name, email, a first password the administrator tells the person, hidden like every password until *Show password* shows it to read out (Sprint 6 item 10), the role as two chips; field errors under their field). Per account: *Make manager* / *Make counter staff*, and *Deactivate* or *Reactivate*, with no confirmation, because each change can be undone in the same row; the banner says what happened (a deactivated person is signed out). *Reset password* (last in the row, R26, PW3) opens a dialog naming the person, with *New password* and *Confirm password* (`ResetStaffPassword`, route 40); the length is the API's (under the field, in its words), and done, the banner says the person has a new password and is signed out everywhere; an account no longer staff closes the dialog and reloads the list. Students and administrators are never listed (R18). Below the accounts, **Forecast log** (EX2, D51; §10.8): two dates, the last 30 days up to the API's today when the page opens, and *Download CSV*, which fetches the API's file with the sign-in cookie and saves it under the name the API gives (`campuscanteen-forecast-log-<from>-<to>.csv`); the API checks the range, and its refusal (`Forecast.InvalidLogRange`, in the API's words, since the API sets the longest range) shows in the section. Days without a forecast give a file with only its header. **Students** (D68, P2; R18 widened): one page of the API's at a time (20, `Canteen:StudentAccountsPageSize`) as a table (name, email, status), *Previous* and *Next* with *Page N of M*; *Search* sends what is typed (the name or email, any case) and starts again at page 1, the heading naming the search and the number of matches; *Deactivate* or *Reactivate* per student, with no confirmation, like the staff's, the focus moving to the button that replaced the pressed one; a deactivated student is signed out at their next request and cannot sign in, their orders untouched. No CSV: the list is paged and nothing the administrator plans needs it. | `GetStaffAccounts`, `CreateStaffAccount`, `UpdateStaffAccount`, `ResetStaffPassword`, `GetForecastLog`, `GetStudentAccounts`, `UpdateStudentAccount` |
| **Manager** (`/manage/...`, A4; desktop first, a tablet works) | **Today** (a dashboard since UI2, D51): today's report (`GetDailyReport` for the API's today) as KPI tiles (ordered of cooked, to collect, picked up, no-show, turned away), the status split of every portion cooked as one stacked bar (picked up, to collect, no-show, left), the portions per dish as a stacked bar each (ordered, left; in serving-line order, the dishes joined for category, a sold-out dish said so in its label and its row) with the same numbers in a table, the sold-out dishes named, the portions turned away sold out with each dish that turned them away when there are any (R19, D47), and each pickup window's bookings as columns over its places with a table of the same numbers, the window the API's clock is in marked *Now*; the time left to order from the API's clock; **each chart's form is the viewer's** (D54, CH2: *Show as* beside its title, remembered per browser and per chart, the default first; the table, the words and the refresh stay the same in every form): the split as *Bar*, *Donut* (the portions cooked in its hole) or *Pie*; the dishes as *Stacked*, *Side by side* or *Share* (a donut of each dish's share of the portions ordered, in serving-line order, offered with 2 to 8 dishes); the windows as *Columns*, *Line* (booked and places, the window now named on its label) or *Fill* (each window's booked as a share of its places, *Full* in words), the window now marked in each; it asks the API again every minute while open, quietly (*Updated 10:42, refreshes every minute*, the time from the API), and a KPI whose number changed pulses once (UI5) while it counts to the new value, keeping the numbers shown under the message when a refresh fails; no export (Reports has the same day); no menu today says so and links to Menus. **Menus:** publishes a menu for a date (today or later) with the chosen active dishes (grouped by category, searchable), one portion count for all of them and the pickup windows the API's settings describe (D3: by default 12 of 15 minutes from 12:00 to 15:00), with one capacity that starts at the API's `maxOrdersPerWindow` (20); a line gives the forecast's total for the date and shares it out over the chosen dishes by the API's dish weights (D45; a dish never served gets an average share, marked new), a suggestion that fills in nothing (R10). Below it, **Published menus**: the menus from today to 14 days ahead (D11), a table since UI4, one row group per menu, with its dishes, portions ordered of cooked and a small bar of the share (a deactivated dish under a plain label), its windows counted with the places booked of those offered and each window under *Each window*, and *Open* or, once its day is closed by the API's clock, *Locked* (a hint, R14); an open menu is **edited in an expanded row** under its own (*Edit*, which closes it again: each dish's portions and each window's places, with what is ordered or booked as the field's minimum; a dish or window removed, *Remove* disabled while it has orders; an active dish or a default window (D3) added, with the publish form's portions and places; *Save changes* sends the full lists, only when something changed; one menu at a time, *Cancel* sends nothing; the API's refusal, `DailyMenu.BelowReserved` among others, shows in the row with the editor still open) or deleted after a second click (*Delete*, then *Confirm delete*); a locked one shows neither, and the API's refusal is shown (`DailyMenu.InUse` when it has orders, `DailyMenu.Locked`); after a delete the list and the forecast are read again, after a publish or a save the list; a delete's or a save's message shows above the list, in view of the row; *Export CSV* saves a row per menu and dish (date, dish, category, ordered, cooked). **A menu copied to another day** (Sprint 6 item 2, CP1; no new route, `PublishDailyMenu`): *Copy to…* on every menu, locked ones too, opens a form in the same expanded row (one at a time, with the editor): a date from the API's today on, starting on the first day without a menu in the list (a day that has one is said under the field), how many dishes with their portions and windows with their places it copies (orders and bookings are not), and *Publish copy*, which sends the same dishes, portions, windows and places; a deactivated dish is left out and the row says how many (with none left, nothing can be copied); the API's refusal (`DailyMenu.AlreadyPublished`, `DailyMenu.DateInPast`, `MenuItem.Inactive`) shows in the row with the form still open; after a copy the list and the forecast are read again and the message shows above the list. *Copy from a past day* (a date up to yesterday, then *Show menu*, `GetDailyMenu`) adds that day's menu first in the table as *Past*, with only *Copy to…* and *Close*, and leaves it out of the export; a day without a menu is the API's `DailyMenu.NotFound`, said above the list. **Dishes:** every dish, active first, as one table at every width (UI4; on a phone it scrolls sideways with the name in view): add one (field errors under their field), edit name, category, price, description and allergens in an expanded row under the dish (both forms: a description field, its length refused in the API's words under it, R21, and the EU's 14 allergens as toggle chips in the list's order, R22, AL2; the table shows each description's first line under the name and an *Allergens* column in words or *No allergens listed*), deactivate or reactivate, delete after a second click; *Liked (30 days)* after *Price* (Sprint 8 item 4): each dish's share of thumbs up over the last 30 days up to the API's today, from one `GetPeriodReport` call (`recentLikes`, no route of its own), worded as the period report's *Liked* (`cc-liked`: *84 % of 25 ratings*, or a dash heard as *Not rated* for a dish without a rating or on no menu then); a side read, so a refusal leaves the dashes and no message, and it is not in the export; a dish on a menu cannot be deleted, which the API says (`MenuItem.InUse`, R13); *Export CSV* saves the rows the table shows (the search applies; no date in the file name; with the description and the allergens, `;` between them). **Forecast** (UI3, D51): the next 5 working days as columns (the likely range as a whisker when there is one), or as a line with the range as a band around it (*Show as*, D54, CH3), and as a table (*Export CSV*: date, portions, likely low and high), then *Per dish*, one table of every dish on the days' published menus by name, its *Liked (30 days)* beside the name (as on Dishes, a display only: the forecast never reads it, R10), then a column per day with its portions and range (D45; a dish not on a day's menu marked, a day without a menu says *No menu yet* in its header and a sentence names those days with a link to Menus; *Export CSV*: a row per day and dish), which forecaster answered and the history it read, or the API's reason when there is too little history. **How accurate it has been** (Sprint 6 item 3, FA2, `GetForecastAccuracy`, D52), loaded on its own so either part shows without the other: the last 10 finished working days with orders, each forecast one working day ahead, as KPI tiles (days checked, off by in portions a day and as a share of the portions ordered, to one decimal; the baseline's two as well when another forecaster answered), the same in a sentence (which did better, when they differ), the forecaster that answered and the days checked, the portions ordered and forecast as a chart (*Show as*, D54, CH3, in the section's heading once the accuracy has loaded: *Lines*, *Columns* side by side, or *Difference*, each day's forecast less the portions ordered above and below zero, as the table's *Difference* says it), and a table of each day's ordered, forecast and difference (*Export CSV*: `campuscanteen-forecast-accuracy-<from>-<to>.csv`, date, ordered, forecast, baseline). While the seasonal-naive baseline answers (D44, our history), the forecast *is* the baseline: the page says so and shows one forecast, not two identical ones. Too few days with orders is an empty state in the API's words (`Forecast.NotEnoughHistory`, whose count the API sets); any other refusal shows in the section. **Reports** (UI3, D51): the day report of any date (today's on open): the totals as KPI tiles (ordered of cooked, to collect, picked up, no-show, turned away), each dish as a stacked bar of picked up, to collect, no-show and left, and a table at every width (the dish column sticky as it scrolls sideways) of cooked, left, ordered, to collect, picked up, no-show and turned away sold out (R19, D47), by name until the manager sorts a column; each window's bookings as columns over its places with a table of the same numbers; both tables with *Export CSV* of what they show, in their order (`campuscanteen-report-dishes-<date>.csv`, `campuscanteen-report-windows-<date>.csv`); a day without a menu says so. *Show as* (D54, CH2) offers the dishes as *Stacked*, *Side by side*, *100 %* (each dish as its own whole) or *Share* (a donut of each dish's share of the portions cooked, with 2 to 8 dishes), and the windows as Today's are. *Day* and *Period* are two chips (Sprint 6 item 4, RP2): **Period** has *From* and *To*, the last 7 days up to the API's today the first time it is chosen, and *Show period* (`GetPeriodReport`); the totals as KPI tiles (days with a menu, cooked, ordered of cooked with its trend, picked up, no-show, turned away) and the API's no-show rate in words, the days with a menu as a line chart of portions cooked, ordered and picked up with a table of every number, (*Show as*, D54: *Lines*, or *Columns* side by side up to 14 days with a menu), and each dish's totals over the period in a table (category, days on the menu, cooked, ordered, picked up, no-show, turned away, and *Liked*: the API's share of thumbs up as a whole percent with the number of ratings, *67 % of 3 ratings*, so one rating reads as one, or a dash heard as *Not rated*, never 0 %; R31, D65), by name; both tables with *Export CSV* (`campuscanteen-period-days-<from>-<to>.csv`, `campuscanteen-period-dishes-<from>-<to>.csv`, the dishes' with *Thumbs up* and *Ratings* as counts, one date when *From* is *To*); a period without a menu says so; the API's refusal shows (`Report.PeriodRequired`, `Report.InvalidPeriod`, and `Report.PeriodTooLong` in the API's words, since the API sets the longest period). **Takings** (D66) on Today, in the day report and for a period (`cc-takings`): the money taken in a sentence, as a bar, a donut or a pie of wallets and counter, and in a table with the refunds and the part kept from no-shows, exported as CSV; a period's days also carry their four amounts in the table and its CSV | `GetCanteenSettings`, `GetMenuItems`, `CreateMenuItem`, `UpdateMenuItem`, `DeleteMenuItem`, `PublishDailyMenu`, `GetDailyMenus`, `GetDailyMenu`, `UpdateDailyMenu`, `DeleteDailyMenu`, `GetDemandForecast`, `GetForecastAccuracy`, `GetDailyReport`, `GetPeriodReport` |
| **Counter staff** (`/counter`, C2; a tablet at the counter first, a phone and a desktop work) | Today from the API's clock and today's orders (`GetDayOrders`) grouped by the menu's pickup windows: the window holding the API's time now first, marked *Now*, then those still to come, then the ended ones, each folded to what it still has to collect (an ended window without orders is left out); the totals to collect, picked up and no-show. A search filters by the student's name in the browser, ignoring case and diacritics. Each window is a table of its orders (UI4), with its progress (orders handed out or marked a no-show, of its orders) as a bar and in words in its header; each order shows the student, the dishes with quantities and its status in words; *Mark picked up* on an order still to collect, *Mark no-show* once its window has ended by the API's clock (a hint: the API decides, R6, R7, and its refusal is shown), and *Undo* on an order marked picked up or a no-show (R27, UC-29). After each action the day is read again, and every 30 seconds while the page is open and its tab seen (CR1), so two counters see each other's work within half a minute; the 30 s read is quiet (no *Refreshing*, the last message kept) and waits while an action or another read runs or while the search box has focus, and an answer overtaken by a later read changes nothing; *Updated* beside *Refresh* gives the time of the last read by the API's clock. *Export CSV* saves the whole day's orders by window (window, student, dishes, status), whatever the search shows, and says beside the button that the file holds students' names. Empty states: no menu today, no orders yet (students can still order and new orders show by themselves, or ordering closed and nobody ordered), every order handed out. **Scan ticket** (UC-30, D64), beside *Refresh*, opens the camera (the back one on a phone) in a dialog and reads the student's QR code (`jsQR`, a few frames a second); the camera starts only when the dialog opens and stops when it closes. A code read closes the dialog and shows its order: the search is cleared, an ended window holding it opens, its row is outlined, scrolled to and its first button focused, and the banner says *Ana Pop: order found. Press Mark picked up.* A scan never marks anything: staff still press the button. An order already picked up, a no-show or cancelled says so; a code that is not ours says *This code is not a CampusCanteen ticket.*; an id not on the list reads the day once more (it may have just been placed), then says *This ticket is not one of today's orders.* A camera refused, missing or failing says so in the dialog and points to typing the name, which always works. Each row says how the order is paid (R32): *Paid from wallet*, or *Pay at counter* with the total to take in cash; the CSV has both. *Top up* and *Pay out* (R34) open the wallet desk in a dialog: the student's email and, for a top-up, the amount; the answer names the student, the money and the new balance, and the fields empty for the next student; an unknown email shows under its field. Top-ups and payouts are not listed by day (M1, 13 Dec 2026) | `GetCanteenSettings`, `GetDailyMenu`, `GetDayOrders`, `MarkPickedUp`, `MarkNoShow`, `UndoOrderMark`, `TopUpWallet`, `PayOutWallet` |

- **The canteen's clock comes from the API (D31):** "today", the cutoff and whether today is closed come from `GET /api/v1/canteen/settings`, never from the browser's clock or a hardcoded 10:00. Changing `Canteen:OrderCutoffLocal` (for example to test after 10:00, §17) changes what the UI shows too. A new menu's pickup windows and their default capacity come from the same response (D3), never from constants in the UI; until it loads, *Publish* stays disabled.
- **Sign-in (D42, step B3):** the API needs a signed-in account on every route but the canteen settings (R16), and takes the student from the sign-in cookie, which is HTTP-only: the UI never reads it. **Three sign-in pages** (chosen by M1, ADR-042 *Sign-in pages*): students, staff (manager and counter staff), administrator. All call `POST /api/v1/auth/sign-in`; an account signed in on another kind's page is signed out again at once and pointed to its own page. The administrator's page also asks for the code of an authenticator app (R17, B4a); an administrator on another page gets `Account.CodeRequired` from the API (its password was right) and is pointed to its own page the same way. **Too many wrong sign-ins (R30, D62, S1):** `Account.TooManySignIns` shows in the page's alert with the minutes left, read from the API's detail (the API sets how long a lock lasts); on the students' page the alert also links to *Set a new password to sign in now* (`/forgot-password`), since a reset lifts the lock at once; staff and the administrator wait it out. Who is signed in is asked from `GET /api/v1/auth/me` when the first guarded page opens and kept in memory only (`SessionStore`). A **401** on any other route means the sign-in ended (expired, or signed out elsewhere): the interceptor sends the user to the area's sign-in page with *Your sign-in has ended* and returns to the same page afterwards. *Sign out* (Me, the staff rail) also empties the cart. Registering does not sign in on the API, so the register page signs in right after with the same details; if that sign-in fails, the account exists, so the page opens the student sign-in page with *Your account was created. Sign in with your email and password.* (`?reason=created`; Sprint 6 review, finding 3). Field errors (`Account.Email*`, `Account.Name*`, `Account.Password*`) show under their field; the length limits come in the API's own words, since the API sets them (R15). **Passwords (Sprint 6 item 10, PW1):** every password field and the administrator's code is hidden, with a *Show password* / *Show code* button at its right edge (`aria-pressed`; a pointer press keeps the focus and the caret in the field), hidden again when the form is sent; `name` and `autocomplete` never change, so password managers still fill it. Register asks for the password twice: whether *Confirm password* matches is the form's own check (the API never receives it), made when *Create account* is pressed: a mismatch shows under *Confirm password* (*The passwords do not match.*) and nothing is sent; it goes when either field changes. **Changing and resetting (Sprint 7 item 2, PW3, D58):** every form that sets a new password asks for it twice with the same check: *Forgot your password?* (`/forgot-password`, routes 37 and 38, students only), *Change password* (route 39: *Current password*, *New password*, *Confirm password*; `Account.CurrentPasswordWrong` under *Current password*) as a section of the student's Me and as a dialog from the staff rail's account card, and the administrator's *Reset password* (route 40). On the forgot page `Account.CodeWrong` also says to check the email, since the API answers it for an email with no student account too (R25). A changed password ends the account's other sessions; the one that changed it stays signed in (a new cookie). Each form carries a hidden, read-only username field with the account's email (`autocomplete="username"`, never sent), so a password manager saves the new password under the right account. After a reset or a change of one's own password the page also hands the new password to the browser (`navigator.credentials.store` with a `PasswordCredential`, `REMEMBER_PASSWORD` in `shared/ui/passwords.ts`), so Chrome and Edge offer *Update password?* at once instead of guessing whether the form succeeded; otherwise a saved entry kept filling the old password (found in item 2's live check, 7 Dec). Firefox and Safari have no `PasswordCredential` and keep their own prompts; the administrator's reset of a staff password is never handed over, since it is not the administrator's own. Dialogs are the browser's `<dialog>` opened as modal (`cc-dialog`): the focus stays inside, Escape and *Close* close it.
- **Fresh data:** every page loads what it shows when it opens, so a menu just published, or an order just placed or cancelled, is visible without reloading the browser.
- **In the UI:** every slice of §7 that a role uses (Sprint 5 step E2 added the last, `UpdateDailyMenu`); Postman still calls each one too.
- **Tests:** specs and end-to-end flows, [§11](#frontend-tests-sprint-4); conventions in the `angular-frontend` and `frontend-testing` skills.

**Design (D43, *the serving line*; the record is [`DESIGN.md`](DESIGN.md)).** Built in Sprint 5 steps A1 to A4 with the `impeccable` and `ux-designer` skills and closed by A5's finish review (verdict *ship*). Brushed steel and lamp-warm food: every dish is a **pan** whose fill bar is the portions left out of those cooked (R4 made visible); the four food colours (saffron soup, paprika main, herb side, beet dessert) are the only saturated colour and always mean food; states (error, success, closed, sold out) have colours of their own; the primary action and every chosen option are the text colour used as a fill. Hairline steel rims, tight radii (4 px, 8 px for panels), one soft lift for what floats; sentence case. `DESIGN.md` holds every token's light and dark value, the type scale, the components and the do's and don'ts.

- **Tokens in code:** CSS variables in `src/styles.css` (both themes), mapped in `tailwind.config.js`, which **replaces** Tailwind's palette, radii and shadows, so no raw colour can be used. The theme follows the device (`prefers-color-scheme`) unless the user picks *Light* or *Dark* in Me or the staff rail (`ThemeStore`, stored in `localStorage`).
- **Contrast is checked, not guessed:** `src/styles.contrast.spec.ts` reads both themes from `styles.css` and asserts every text pair at 4.5:1 or more and every fill, control border and focus ring at 3:1 or more (WCAG 2.2 AA).
- **Type:** Archivo, set semi-condensed (`font-display`), for headings and every number; Public Sans for the rest; both bundled from `@fontsource-variable` (OFL, no CDN), with tabular figures and the Romanian letters ș ț ă î â.
- **Base components** (`shared/ui/`): `button[ccButton]`, `cc-field` with `input[ccInput]`, `button[ccChip]`, `cc-pan` (full, "Only N left" at 20 % or less, "Sold out" hatched: every state reads without colour) and `button[ccWindowSlot]` (one mark per place, "N left" or "Full") and `cc-dialog` (a modal `<dialog>` named by its heading, with *Close*; PW3; its content shows only while open, but content that starts something when created goes in the page's own `@if`, QR1), `cc-qr-code` (D64: a QR code as one SVG path in `qr-ink` on `qr-paper`, the same dark on white in both themes).
- **QR codes (D64, Sprint 7 item 12):** `qrcode` 1.5.4 (MIT) draws the ticket's code and `jsqr` 1.4.0 (Apache-2.0) reads it at the counter, both pinned and each imported only when first needed, so each is a lazy chunk of its own (about 8 KB and 27 KB compressed) that the first page never loads. Both are CommonJS, listed with `qrcode`'s `dijkstrajs` in `angular.json`'s `allowedCommonJsDependencies`. The code holds `campuscanteen:order:<id>`; the browser's `BarcodeDetector` is not used (Chrome and Edge on Windows lack it). The camera, the decoder and the matrix builder are injection tokens (`CAMERA`, `QR_DECODER`, `QR_MATRIX` in `shared/ui/qr.ts`), so specs fake what jsdom lacks.
- **Tables, charts and exports (D51, Sprint 6 item 9; the foundations in step UI1, each page moves onto them in the steps after):**
  - **Tables:** `cc-table-frame` (a toolbar slot above a frame that scrolls sideways on a phone, a named region a keyboard can scroll), `table[ccTable]` (the `.cc-table` classes in `styles.css`: a header that sticks inside the frame, hairlines, `td.cc-num` for numbers in the display face; `stickyFirst` keeps the first column in view) and `button[ccSortHeader]` with `nextSort`, `ariaSort` and `sortRows` (text in the reader's order ignoring case and accents).
  - **Charts:** Apache **ECharts 6.1.0** (Apache-2.0, pinned), drawn as SVG, loaded only by `shared/ui/charts/echarts.ts` with the bar, line, pie and custom series, the grid, tooltip and aria components and the universal transition registered (the legend is ours, in HTML). It sits in the lazy chunk of a page that shows a chart: about 607 kB raw, 178 kB transferred since D54's pie and morph (568 kB and 165 kB before), never in the initial bundle (327 kB raw, 89 kB transferred before UI1; about 3 kB more CSS after it). Pages use `cc-chart` (created after the first render, redrawn when its spec changes, fitted to a new height before it draws, resized with a `ResizeObserver`, disposed with the page, not animated under reduced motion; with motion, a new form morphs out of the old one, D54, and a pie's shares and total come in after its slices: the spec's `enter` frame without them first, then the settled options on ECharts' `finished` event, faded in through `data-labels-in`, while a pie redrawn as a pie, Today's refresh, keeps them, CH3) and the option builders (imported from `chart-options.ts`, which re-exports them from their files by kind since F6: `chart-base.ts` for what they share, the spec, tones, axes, labels and words, then `bar-charts.ts`, `column-charts.ts`, `line-charts.ts` and `pie-chart.ts`, each builder made of small named parts) `barChart`, `columnChart` (a capacity as the track behind each column, the range as whiskers, one column marked), `stackedBar`, `lineChart` (dashed for a reference, a likely range as a band, said in its words as the columns' whiskers are), `sparkline`, and D54's `pieChart` (a pie, or a donut with the total in its hole, at most `PIE_MAX` 8 parts, `fitsPie`), `groupedBars` (side by side), `percentBars` (100 %), `fillColumns` (booked as a share of places) and `divergingColumns` (above and below zero). *Show as* (`cc-chart-choice`, D54) switches a chart's form, remembered per browser and per chart by `ChartChoiceStore` (`cc.chart.<chartId>`): on Today and Reports since CH2 (`today-split`, `today-dishes`, `today-windows`, `report-dishes`, `report-windows`, `period-days`; the windows' forms shared in `features/manage/window-chart.ts`) and on Forecast since CH3 (`forecast-days`, `forecast-accuracy`). Each builder returns the options with the same numbers in a sentence, which is the chart's accessible name, and the page shows them as text too, plus the legend for two series or more, which `cc-chart` draws in HTML above the plot so it wraps on a phone instead of covering the plot. Marks are square where they meet the baseline or each other and 2 px off square at their free end (`DESIGN.md` *Shapes*). `cc-kpi` is a KPI tile: a number that counts up, "of N", a signed change coloured by whether its direction is good, and a sparkline. Colours come from `ChartThemeStore`, which reads the tokens again when the theme changes: two steps of one steel blue (`chart-1`, `chart-2`) for plain series, told apart by lightness (colour-blind ΔE about 24 in both themes) and by the legend, a recessive `chart-grid`, eight categorical hues for a dish's share (`chart-cat-1` to `8`, D54, neighbours checked for colour blindness, so a donut keeps the page's order), and the food and state colours with their D43 meaning.
  - **Exports:** `core/export/csv.ts` (`csvTable`, `toCsv`, `downloadCsv`: UTF-8 with a byte-order mark, RFC 4180 with CRLF, a header in words; text a spreadsheet would run as a formula gets a leading apostrophe) and `cc-export-csv`, the *Export CSV* button with an optional note of what the file holds. Offered by Reports (the day's dishes and windows; the period's days and dishes since RP2) and Forecast (the days, and per dish) since UI3 (its accuracy's days since FA2), and by Menus, Dishes, Staff accounts and the Counter since UI4; a list that is not a day's (dishes, staff accounts) has no date in its file name. The forecast log is the one export the API builds (route 29): the administrator's page downloads it as a blob (`ForecastApiService.getLog`), reads a refusal's problem details back from the blob (`withProblemFromBlob`) and takes the file name from `Content-Disposition` (`attachmentName`), then saves it the same way (EX2). Every export was checked once more in EX2: the end-to-end flows download Reports' two (and the period's two since RP2), Dishes', Published menus', Staff accounts' and the forecast log, and compare the header and a row with the table; Forecast's two and the Counter's need history or orders on today, which a fresh e2e database cannot have, so they were checked by hand on a SYNTHETIC copy.
  - **Expanded rows (UI4):** a row's editor (a published menu's, a dish's) opens in a row spanning every column (`td.cc-expanded`); its form (`.cc-expanded-body`) is as wide as the frame and sticks to its left edge, so on a phone it never needs sideways scrolling (the frame is a CSS size container, `cqw`).
- **Motion and focus:** one ease-out curve; `duration-quick` (120 ms) and `duration-base` (200 ms) for controls, `duration-reveal` (400 ms, `animate-reveal`) for what arrives, `duration-count` (800 ms) for a number counting up (D51). The values are in `styles.css` (`--motion-*`), `tailwind.config.js` and `shared/ui/motion.ts` (`MOTION`, `countUp`, `counted`, `arrived`, `REDUCED_MOTION`). What moves (UI5): pans fill on arrival and ease to a new level, the student menu's cutoff ring drains in and its portions count up, the ticket prints on the order page after a place or a change (`animate-print`), KPI numbers count up and charts grow in on Today, Reports and Forecast, and on Today a changed KPI pulses once (`animate-pulse-once`). All motion is off under reduced motion, ECharts' too. A 2 px focus ring in the text colour on every control; touch targets at least 44 px.
- **Accessibility (WCAG 2.2 AA, Sprint 7 item 5; the record is `DESIGN.md`, *Accessibility*):** the focus is never left on nothing: when the control that had it goes (a row's action at the counter, the cart's last *One less*, a form's next step, a delete's *Keep*), it moves to what replaced it (`focusWhenRendered`). What changes without a page load is said: a message goes into a wrapper already in the page with `aria-live="polite"` and carries `role="status"` or `role="alert"` itself (`cc-field` does it for a field's error); the counter's counts are one `aria-atomic` sentence, said when a number changes; the cart says each change (`CartStore.said`, one hidden region in the student shell). An accessible name starts with the words in view (2.5.3). A row of controls that scrolls has padding for the focus ring and `ccFocusRoom`, and `cc-table-frame` scrolls a focused control clear of its edges and its sticky first column (`revealFocused` in `shared/ui/focus.ts`: a browser leaves it flush with the edge, the ring cut). A chart's tooltip and the folded rail's names can be hovered and go on Escape (1.4.13). Under forced colours the chosen and current items take the system's selection colours and the data marks keep their own (one block in `styles.css`).

## 9. The hard rule: stock never goes negative

### 9.1 What happens when two students want the last portion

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

### 9.2 Design notes for SQLite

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

### 9.3 How we prove it

1. **Deterministic tests** (`tests/CampusCanteen.Api.IntegrationTests/Persistence/EfUnitOfWorkConcurrencyTests.cs`, done): two `DbContext`s load the same menu before either saves. When both reserve the last portion, or book the last slot place, the first save wins and the second returns `Concurrency.Conflict`; `PortionsLeft` stays 0 and `Booked` stays at capacity. After the conflict, `Reset()` and a fresh read see the portion gone, so the retry (D1) gets `DailyMenu.SoldOut`. A cancel and a pickup of one order, read by both before either saves, end the same way: the second save returns `Concurrency.Conflict` and the order keeps the first status. None of it depends on timing.
2. **Load test** (`Features/Orders/PlaceOrder/PlaceOrderLoadTests.cs`, done): 5 portions, 20 students order at once through `WebApplicationFactory<Program>`, each request on its own connection (`ParallelCanteenApiFactory`). Every response is a 201 or a 409 (`DailyMenu.SoldOut` or `Concurrency.Conflict`), and the database holds exactly one order, one reserved portion and one slot booking per 201. It runs 20 times on a file database in SQLite's default journal mode, as `canteen.db` runs, and 20 times on a shared-cache in-memory database.
   - **What it asserts, and why not "exactly *k* × 201":** with one retry (D1), a burst can leave a student with `409 Concurrency.Conflict` after losing twice, so "every portion is sold" is not guaranteed by design. The test asserts what *is* guaranteed: never more than *k* sold, `PortionsLeft = k − sold`, never negative. In practice every one of over 300 runs sold exactly 5; up to 5 students per run lost twice.
   - **What it found:** under parallel load the API now and then answered with a **500** (3 of 13 full test runs failed this way, a handful of requests among thousands): `SQLite Error 5` (`unable to delete/modify collation sequence due to active statements`, or `database is locked`) while Microsoft.Data.Sqlite reset a **pooled** connection on its way back to the pool. The data was never wrong (the 500 came before any save), but a 500 is not an acceptable answer. Fix: connection pooling is off for every SQLite connection (`UseCanteenSqlite`, D29). After it, 15 full test runs (600 load runs) had no 500.
3. **Live Postman demo** (done): [`postman/HardRuleDemo.postman_collection.json`](postman/HardRuleDemo.postman_collection.json), run by [`postman/run-hard-rule-demo.ps1`](postman/run-hard-rule-demo.ps1). Its setup creates a SYNTHETIC dish, a one-portion menu and two students. The runner starts two Newman processes with separate student sign-ins and cookie jars; a temporary loopback barrier waits until both signed-in clients are ready to send their order before releasing them. It verifies their request intervals overlap, exactly one returns 201 and the other 409 (`DailyMenu.SoldOut` or `Concurrency.Conflict`), and the menu has `portionsLeft: 0`.

---

## 10. AI module: GetDemandForecast

### 10.1 The question it answers

> "How many portions should the kitchen plan for each of the next 5 working days?"

The manager uses the answer when filling in `PortionsTotal` in `PublishDailyMenu`. **The forecast never changes stock or menus by itself (R10).**

### 10.2 Pipeline

```mermaid
flowchart LR
    S["Seed tool<br/>SYNTHETIC weeks"] --> DB[("SQLite")]
    APP["Real orders<br/>PlaceOrder / CancelOrder"] --> DB
    DB --> Q["Daily series query (Infrastructure)<br/>shared with GetDailyReport"]
    Q --> API["GET /api/v1/menu/forecast?days=5<br/>fits SSA on the series, per request"]
    API --> F["next working days<br/>with a 95 % interval"]
    API --> LOG[("ForecastLogs<br/>one row per request")]
    Q --> EV["Evaluate tool<br/>rolling backtest, same forecasters"]
    Q --> ACC["GET /api/v1/menu/forecast/accuracy?days=10<br/>one-day-ahead, D52"]
    ACC --> BT["Shared Backtest<br/>forecast vs baseline MAE/MAPE"]
    EV --> RP["MAE: model vs baseline<br/>written to README"]
```

### 10.3 Data

- **Series definition (decision D6):** one value per **working day** = total portions in orders for that date with status `Placed`, `PickedUp` or `NoShow` (cancelled orders are excluded; no-shows count because the food was cooked). The history may reach the last **finished** working day (today once its cutoff has passed, else the day before) and goes back `Ai:HistoryWorkingDays` (130). Working days without any counted portions at either **end** are dropped: no menu yet, or none today, is no data, not zero demand (D38); one inside the range counts as 0. The forecast then counts its steps from the series' last day, so the target dates stay right.
- **Target (decisions D5, D45):** we forecast the **total**: menus change every day, so a dish's series has gaps on the days it is not served, and SSA needs a continuous series. **Per dish (D45)**, each day's total is split over that day's published menu by the dishes' **weights**: a dish's weight is the mean, over the history days it was on a menu with demand, of its share of that day's demand times the number of dishes on that menu (1.0 = an average dish; a dish nobody wanted on such a menu counts 0; a dish never served weighs 1.0). A dish's demand is its counted portions plus the portions it turned away sold out (D47, R19), so a dish that sold out is not weighed by what there was of it. The split rounds by the largest remainder, so the dishes add up to the day's portions; the bounds are split the same way. `DishShares` (Forecasting) does the arithmetic; `IDishDemandSource` reads each menu's dishes with their counted portions over the same D6 query and their portions turned away (`DemandQueries.TurnedAway`).
- **Working days only:** weekends and public holidays are not part of the series, so the weekly pattern has period **5**, not 7. A `WorkingDayCalendar` (configurable holiday list, owned by M2) maps forecast steps 1..5 to real dates.
- **Synthetic data first:** the Seed tool (`tools/CampusCanteen.Seed`, Sprint 4) writes 26 weeks of orders ending the working day before today. Demand per working day: 380 portions × a weekday shape (Monday 1.15, Tuesday 1.05, Wednesday 1.00, Thursday 0.95, Friday 0.80) × a slow trend (+0.1 % a working day) × an exam-period dip (0.65 by default in weeks 5 and 6 of the range) × noise (±6 %), from `Random(seed)`. `--exam-weeks 22,23` replaces the default dip weeks for a later held-out regime; week numbers are 1-based from the range start. If omitted, `--weeks 26 --seed 42` retains its existing synthetic behavior. Weekends and `Canteen:Holidays` are skipped, the same calendar the forecast uses (Mon 1 June 2026, Whit Monday and Children's Day, is in the list for this). It writes **through the domain**: four dishes named `"... (SYNTHETIC)"`, each with a SYNTHETIC description and allergens (D49, R21, R22), one menu a day published with that day as "today", one order per student, portions and a pickup window reserved, then about 92 % picked up, 5 % no-show and 3 % cancelled before the cutoff, with that day's instants; so every rule holds in the seeded data. Same seed on the same day, same history. Each pickup window's capacity is sized from the orders planned into it, plus a margin, like the stock, so a booking never finds its window full. **SYNTHETIC ratings** (Sprint 8 item 3, R31, D65): about 40 % of the picked-up orders are rated, a thumbs up or down for every dish on them, through `DishRating.Rate` an hour after the order's pickup window on its menu day; each dish has its own liked share (soup 0.62, schnitzel 0.84, risotto 0.71, apple pie 0.88), so the period report's *Liked* tells them apart. The ratings draw from a **second** `Random` made from the seed (`SyntheticRatings`), never the one that plans the orders, so a seed's menus and orders are exactly what they were before ratings existed and §10.6's Evaluate numbers still hold (seed 42, 26 weeks, 12 Dec 2026: all 50,116 order lines identical to a run without ratings; two runs gave the same 18,402 ratings, 75 % thumbs up). **SYNTHETIC** run (seed 42, on 11 Nov 2026): 129 working days (13 May to 10 Nov 2026), 43,796 orders (1,273 cancelled), 186 to 500 counted portions a day (48,768 in all), about 3 minutes; the same seed again gave the same history. Every generated file and every README number based on it is marked **SYNTHETIC**.

### 10.4 Model

`ForecastBySsa` from `Microsoft.ML.TimeSeries`. Its key parameters are `windowSize` (L, the trajectory-matrix window), `seriesLength` (N, the buffer kept for modelling), `trainSize` (how much of the series is used for training) and `horizon` (values to forecast), plus `confidenceLevel` (default 0.95) with lower/upper bound columns for the interval.

Parameters, as Spike A ([§16](#16-verify-before-building)) settled them:

| Parameter | Value | Why |
| --- | --- | --- |
| `windowSize` | **10** | two working weeks. With 5 (one week, the period itself) SSA forecast a flat line on the SYNTHETIC history and missed the weekday pattern; with 10 it followed it (Monday high, Friday low) |
| `seriesLength` | 60 | six windows of buffer; it must be greater than `windowSize` |
| `trainSize` | the real history length | ML.NET refuses `trainSize` ≤ 2 × `windowSize` ("The input size for training should be greater than twice the window size"), so **at least 21 working days** for a window of 10 |
| `horizon` | 5 | the brief asks for the next 5 working days |
| `confidenceLevel` | 0.95 | interval returned to the manager |

`Ai:WindowSize`, `Ai:SeriesLength` and `Ai:Rank` configure the API's SSA variant (defaults: `10`, `60` and `null`, meaning automatic rank). The window must be at least 2, the series length must exceed the window, and a specified rank must be from 1 to the window minus 1 (ML.NET's own limit; with a rank the forecaster asks ML.NET for its `Fixed` rank selection, which alone honours it). `Ai:HistoryWorkingDays` must provide at least `2 × windowSize + 1` working days. The model name includes all three variant parameters, for example `ssa-w10-s60-rauto` or `ssa-w7-s28-r3`. The series length has no effect on our forecasts, since nothing is fed to the model after training (D36). The Sprint 5 sweep left these defaults unchanged and kept `Ai:Provider = Baseline` (D44; §10.6).

**Check the real history, not the parameter.** ML.NET validates only the `trainSize` it is given, not the rows it receives: with `trainSize` 130 and only 5–20 real days it trains without an error and then forecasts **0 portions with a zero-width interval**. The forecaster therefore counts the real series itself and serves the baseline when it has fewer than 2 × `windowSize` + 1 days (D35).

**Window 10 is not enough on its own.** Spike A saw a window of 10 follow the weekly pattern. On the seed-42 SYNTHETIC history of 11 Nov 2026 (trend, exam dip, noise), the same parameters with ML.NET's automatic rank forecast an almost flat line, and lost to the baseline (§10.6, run 1). On a clean weekly shape they do follow it (`SsaDemandForecasterTests`).

### 10.5 Response

```json
{
  "mode": "ml",
  "model": "ssa-w10-s60-rauto",
  "generatedAtUtc": "2026-12-07T08:12:00Z",
  "historyFrom": "2026-06-15",
  "historyTo": "2026-12-04",
  "historyDays": 125,
  "days": [
    {
      "date": "2026-12-08", "portions": 412, "lower": 371, "upper": 455,
      "dishes": [
        { "menuItemId": "0199…", "name": "Apple pie", "portions": 89, "lower": 78, "upper": 99 },
        { "menuItemId": "0199…", "name": "Tomato soup", "portions": 172, "lower": 155, "upper": 190 },
        { "menuItemId": "0199…", "name": "Vegetable risotto", "portions": 151, "lower": 138, "upper": 166 }
      ]
    },
    { "date": "2026-12-09", "portions": 398, "lower": 352, "upper": 447, "dishes": [] }
  ],
  "dishWeights": [
    { "menuItemId": "0199…", "name": "Apple pie", "weight": 0.61, "daysServed": 125 },
    { "menuItemId": "0199…", "name": "Green salad", "weight": 1.0, "daysServed": 0 }
  ],
  "note": "Suggestion only. Stock is never changed automatically."
}
```

`mode` is `"ml"` (SSA), `"baseline"` (the seasonal naive, also when SSA falls back) or `"fake"` (tests); `model` names the forecaster that answered. The history is the working days that fed it, ending at the last finished working day. Portions are rounded **up**; the lower bound is **clipped at 0** (SSA intervals can go negative). `dishes` (D45) is the day's published menu by name, each dish with its share of the day: its portions add up to the day's, its bounds stay around its portions; empty while no menu is published. `dishWeights` lists every active dish by name with its weight (2 decimals) and `daysServed`, the history days with orders it rests on (0: never served, weight 1.0), so a menu not yet published can be split too. `days` outside 1..10 is `400 Forecast.InvalidDays`; fewer than 5 working days of history (not even the baseline can answer) is `422 Forecast.NotEnoughHistory`. When SSA cannot answer (fewer than `2 × windowSize + 1` working days, 20 or fewer with the default window, or `Forecast.ModelUnavailable`: ML.NET's native code would not load), the baseline answers with `"mode": "baseline"` and the forecast log keeps SSA's error code as the fallback reason; `Forecast.ModelUnavailable` is never an HTTP answer.

**Ratings beside the forecast (Sprint 8 item 4).** The Forecast page's *Per dish* shows each dish's liked share over the last 30 days (route 30, R31) next to its name. It is a display only: the forecast reads no rating, its numbers and its response are unchanged (R10).

### 10.6 Evaluation (not a unit test)

- **Baseline:** seasonal naive, "the same weekday last week".
- **Method:** rolling-origin backtest over the last 6 weeks: train on everything before Monday, forecast Monday–Friday, compare with actuals; repeat for each week.
- **Metric:** MAE (portions/day), also reported per weekday.
- **Acceptance:** the ML model is used only if its MAE is lower than the baseline's on the held-out weeks. If it is not, the API serves the baseline and we document why. **That is a valid result, and the lesson.**

| Run | Data | Model MAE | Baseline MAE | Winner | Notes |
| --- | --- | --- | --- | --- | --- |
| 1 · 11 Nov 2026, `ssa-w10` (window 10, series 60, ML.NET's automatic rank) | SYNTHETIC, seed 42: 129 working days (13 May to 10 Nov 2026); the last 6 weeks, 27 forecast days | **39.5** | **17.4** | Baseline | SSA forecast an almost flat line (about 424 a day): it smoothed the weekday pattern away. The API kept `Ai:Provider = Baseline`; the Sprint 5 sweep is below |

**Tuning sweep (24 Nov 2026, SYNTHETIC; item 3, by M5, rank re-run by M1).** Two databases of 129 working days each (26 May to 23 Nov 2026); each backtest covers the last six weeks (26 forecast days). Seed 42 keeps the default exam dip in weeks 5 and 6; seed 99 moves the dip (factor 0.65) to weeks 22 and 23, a regime change inside the evaluated range. Each variant is fitted with windows 5, 7, 10 and 14, series lengths 28 and 60, and ML.NET's automatic rank or ranks 1 to 4.

- **Series length changes nothing here:** both lengths gave the same MAE for every window and rank. ML.NET uses it as the buffer for observations fed in after training, and we never feed any: SSA is fitted on the whole history at every request (D36).
- **The rank needs ML.NET's `Fixed` selection:** with its default (`Exact`) ML.NET ignores the given rank, so M5's first sweep gave ranks 2 to 5 the automatic rank's numbers. `SsaDemandForecaster` now passes `Fixed` with a rank (a test proves a rank changes the forecast), and a rank must be below the window, as ML.NET requires. The table below is the re-run.

| Seed (SYNTHETIC) | Window | Automatic rank | Rank 1 | Rank 2 | Rank 3 | Rank 4 | Baseline |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 42, dip in weeks 5–6 | 5 | 48.6 | 41.7 | 86.5 | 95.3 | 114.2 | **19.3** |
| | 7 | 36.3 | 44.7 | 35.7 | 25.1 | 24.3 | **19.3** |
| | 10 | 20.6 | 41.2 | 45.2 | 33.8 | 39.0 | **19.3** |
| | 14 | 21.6 | 41.8 | 37.8 | 33.9 | 33.0 | **19.3** |
| 99, dip in weeks 22–23 | 5 | 116.4 | 74.6 | 93.1 | 82.5 | 237.6 | **64.0** |
| | 7 | 78.8 | 83.2 | 78.5 | 73.5 | 73.4 | **64.0** |
| | 10 | 93.3 | 88.5 | 95.7 | 87.9 | 85.2 | **64.0** |
| | 14 | 88.1 | 92.5 | 95.2 | 92.8 | 92.8 | **64.0** |

MAE in portions a day, lower is better. By weekday (Monday to Friday), the best variant of each seed against the baseline: seed 42, `ssa-w10-s60-rauto` 27.8, 14.4, 18.6, 22.0, 18.6 vs 12.8, 20.0, 24.0, 21.2, 19.8 (SSA wins Tuesday and Wednesday, loses Monday by most); seed 99, `ssa-w7-s60-r4` 70.8, 87.4, 74.8, 76.2, 58.4 vs 71.3, 69.8, 63.8, 64.4, 49.4.

**Reproduce (PowerShell from the repository root; each seed about 3 minutes, each sweep under a minute):**

```powershell
dotnet run --project tools/CampusCanteen.Seed -- --weeks 26 --seed 42 --db "$env:TEMP\campus-canteen-ssa-seed42.db"
dotnet run --project tools/CampusCanteen.Seed -- --weeks 26 --seed 99 --exam-weeks 22,23 --db "$env:TEMP\campus-canteen-ssa-seed99-exam22-23.db"
dotnet run --project tools/CampusCanteen.Evaluate -- --weeks 6 --windows 5,7,10,14 --series-lengths 28,60 --ranks auto,1,2,3,4 --db "$env:TEMP\campus-canteen-ssa-seed42.db"
dotnet run --project tools/CampusCanteen.Evaluate -- --weeks 6 --windows 5,7,10,14 --series-lengths 28,60 --ranks auto,1,2,3,4 --db "$env:TEMP\campus-canteen-ssa-seed99-exam22-23.db"
```

The history ends the working day before the seed runs, so another day gives other dates and slightly other numbers.

**Decision from the sweep (D44):** no variant beats the seasonal-naive baseline on either seed. The closest are `ssa-w10-s60-rauto` on seed 42 (20.6 vs 19.3) and `ssa-w7-s60-r4` on seed 99 (73.4 vs 64.0). The API keeps `Ai:Provider = Baseline` and the defaults (window 10, series 60, automatic rank). These are SYNTHETIC results, not a claim about real canteen demand: the generator's demand is a weekly shape times noise, which "the same weekday last week" captures by construction.

How to read it: MAE is the average number of portions a forecast was off by, per day; lower is better. Each week is forecast from every working day before it, as the API would have answered the weekend before. The Evaluate tool accepts one variant (`--window 7 --series 28 --rank 3`) or a Cartesian sweep (`--windows 5,7,10,14 --series-lengths 28,60 --ranks auto,1,2,3,4`; a rank must be below every window swept). It always compares variants with the seasonal-naive baseline on the same forecast weeks; its table reports overall and weekday MAE, then a verdict for every SSA variant, then the portions turned away sold out (R19) from the first evaluated week on, and on how many days: the actuals leave them out (D47), so a week with many is read with that in mind. The SYNTHETIC history has none (the Seed tool sizes stock from the orders it plans).

### 10.7 Pitfalls we have already identified

| Pitfall | What we do about it |
| --- | --- |
| Synthetic data teaches the model the rule that generated it | Say it explicitly in the results; also evaluate on a seed with a regime change (exam weeks) the generator did not use for training |
| Censored demand: when a dish sells out, "sold" < "wanted" | Counted (D47, R19): `PlaceOrder`'s `SoldOut` refusals, once per student, dish and day, shown in the day report, added to a dish's portions in its D45 weight, and printed by the Evaluate tool beside its table. The daily series (D6) stays portions served. The count is a **lower bound**: the student UI already blocks a sold-out dish, so the API refuses only stale pages and races; students who saw *Sold out* and chose something else are not counted |
| Calendar days vs working days | Series contains working days only; calendar maps steps to dates |
| Holidays and semester breaks break the pattern | Holiday list in config; exam/break weeks marked in the synthetic data |
| Negative or fractional forecasts | Clip at 0, round up |
| Stale model | None: SSA is fitted on the current series in every request (D36), so a forecast always starts from the latest finished working day; `historyTo` in the response shows which |
| The time-series engine is stateful | Nothing is kept between requests: each one fits its own model and creates its own prediction engine, never fed new observations |
| Too short a history forecasts zeros silently (Spike A) | The SSA forecaster counts the real series and returns `NotEnoughHistory` itself at 20 days or fewer, before ML.NET runs (D35) |

### 10.8 Forecast log (D37)

Our teacher asked, informally and optionally (for a paper he may write), for a record of the AI's requests, response times, models and the machines that ran them. We provide what the forecast already has, and nothing more: one row per forecast request in the `ForecastLogs` table. Each row holds the time, the request (`days`, the history range and length), the forecaster configured and the one that answered (with the fallback reason), the outcome, the total and model times (from `TimeProvider`), the forecast portions, and the machine (a label we choose, OS, architecture, CPU, cores, memory, .NET version). It is telemetry: written outside the unit of work, so the query still changes no menu, stock or order (R10), and a failed write never fails the forecast. The input is daily counts, no personal data. The administrator downloads it as CSV (Sprint 6, D51): `GET /api/v1/forecast/logs?from=&to=` (§7) answers the rows of those canteen-local days, oldest first, one column per field named as in the table (times in UTC, `yyyy-MM-ddTHH:mm:ss.fffZ`), in the format of the UI's other exports (UTF-8 with a byte-order mark, RFC 4180, CRLF; `Api/Common/Csv.cs` mirrors the frontend's `core/export/csv.ts`). The administrator's page offers it as *Forecast log* (§8.5, EX2), the last 30 days by default.

### 10.9 Forecast accuracy (D52, FA1)

The manager can call `GET /api/v1/menu/forecast/accuracy?days=10`; it is not mapped on the brief's `/api` alias. `days` defaults to 10 and accepts 5–20. The handler reuses `IDemandSeriesSource`, `ForecastPlan.Series`, the canteen's working-day calendar and the configured forecaster (with the seasonal-naive fallback). The history is the same D6 series as the forecast: working days only, zeroes retained for no-order days inside the range. It scores the latest requested **finished working days with orders**. For each scored day, the forecast is made from the history strictly before that day: the backtest is one working day ahead, not one forecast for a whole week.

The response names the forecaster that answered (`model`), gives `forecastMae` and `forecastMape` for it, `baselineMae` and `baselineMape` for the seasonal-naive baseline, and one `days` row per scored date (`date`, `ordered`, `forecast`, `baseline`):

```json
{
  "model": "seasonal-naive",
  "forecastMae": 12.4,
  "forecastMape": 8.7,
  "baselineMae": 12.4,
  "baselineMape": 8.7,
  "days": [
    { "date": "2026-11-26", "ordered": 410, "forecast": 398, "baseline": 398 }
  ]
}
```

MAE is the mean absolute difference in portions. MAPE is the mean absolute percentage error, `abs(forecast - ordered) / ordered × 100`; zero-ordered days are omitted from its denominator. A request outside 5–20 returns `400 Forecast.InvalidAccuracyDays`; too few scored days or insufficient history for the one-day-ahead baseline returns `422 Forecast.NotEnoughHistory`. The query is read-only: it neither changes business state nor adds a `ForecastLogs` row (R10). Evaluate and the API call the same `Backtest` implementation; Evaluate keeps its weekly rolling-origin windows and its printed output (§10.6).

---

## 11. Testing strategy

```mermaid
flowchart TB
    P["Postman + Newman<br/>at least 3 requests per slice: happy path, 404/400, edge case"]
    I["Integration tests<br/>WebApplicationFactory + in-memory SQLite<br/>status, body and database state"]
    H["Handler tests<br/>hand-written fakes: repositories, UoW, TestClock, forecaster"]
    D["Domain unit tests<br/>aggregates, value objects, state machine, time rules"]
    P --- I
    I --- H
    H --- D
```

**Tools:** xUnit, **FluentAssertions pinned to `7.*`** (7.x is Apache 2.0; 8.x is not), coverlet for coverage, ReportGenerator for the HTML report. No mocking library.

### Naming (Sprint 2, binding)

- Test class: `<ClassUnderTest>Tests`, for example `MenuItemTests`, `PlaceOrderHandlerTests`.
- Test method: `Given_<state>_When_<action>_Then_<expected>`, for example `Given_LastPortionLeft_When_TwoStudentsOrder_Then_OneGetsConflict`.
- Traceability to [§5](#5-business-rules-catalogue) goes in a trait, not in the name: `[Trait("Rule", "R4")]`.
- Test files mirror the production folders: `src/CampusCanteen.Api/Features/Orders/PlaceOrder/PlaceOrderHandler.cs` → `tests/CampusCanteen.Api.Tests/Features/Orders/PlaceOrder/PlaceOrderHandlerTests.cs`.

```csharp
[Fact]
[Trait("Rule", "R1")]
public async Task Given_ClockAt10Local_When_PlacingOrder_Then_ReturnsOrdersClosed()
{
    var clock = TestClock.AtLocal(2026, 11, 3, 10, 0, 0);
    var handler = CreateHandler(clock);

    var result = await handler.Handle(ValidCommand(), CancellationToken.None);

    result.Error.Code.Should().Be("Order.OrdersClosed");
}
```

### Rules for every test

- Arrange / Act / Assert, separated by blank lines.
- One behaviour per test; no `if`, loops or other logic inside a test; `[Theory]` for input variants.
- Hand-written fakes only; the clock is always a `TestClock`, never `DateTime.Now`.
- No dependence on test order; no shared mutable state between tests.
- Assert on behaviour (results, returned data, stored state), not on implementation details (which private method ran).

**Hand-written fakes:**

- `TestClock : TimeProvider`: a fixed "now" given in canteen local time (`TestClock.AtLocal(...)`, `MondayMorning()` = Mon 2 Nov 2026 09:30 Bucharest) and `Advance(TimeSpan)`. One file, `tests/Shared/TestClock.cs`, linked into test projects that need a clock. The handler tests add `ToCanteenClock()` (an extension in `Fakes/`) for the real `CanteenClock` on top of it; `CampusCanteen.Tools.Tests` does not need a clock.
- `FakeMenuItemRepository`, `FakeDailyMenuRepository` (honour the interfaces' error contract; can be told to fail the next add, update or delete), `MenuItemBuilder` and `DailyMenuBuilder` (valid data through the real domain factories), `FakeUnitOfWork` (can be told to simulate a concurrency conflict on the next commit), fake read interfaces for the query handlers.
- `FakeAccountRepository`, `FakePasswordHasher` (`"hashed:" + password`, counts its hashes so a test proves a refused password was never hashed) and `AccountBuilder` (Sprint 5).
- `FakeDemandForecaster`: a fixed formula (for example `100 + 10 × weekday`) so forecast endpoint tests are deterministic and never touch ML.NET.

### Coverage

- Target: **100 % line and branch coverage of the domain and the handlers**, measured with coverlet and shown as a ReportGenerator HTML report. CI builds it on every run, fails below 100 % and uploads it as `coverage-report` (§13); locally it goes to `coverage/report/` (§17). The report is not committed (D46): the whole `coverage/` folder is gitignored.
- **Where to see it without running anything:** every CI run's summary page (*Actions* → the run) shows both coverage summaries, the backend's (ReportGenerator) and the frontend's (the specs'), and the run's artifacts hold both HTML reports, `coverage-report` and `frontend-coverage-report`, for 7 days (D34).
- **Current (Sprint 8, with SYNTHETIC ratings in the seed, S1, HTTPS outside Development, F1, the report readers' own tests, F4, the reshaped code of F5, the adapters' and repositories' own tests, F7, payments' domain and order handlers, W1, the wallet's routes and the takings, W2, each order's payment and total read back, W3, D66, the top-up by card, W4, D67, the profile's API, P1, D68, and the development credentials, F8, D69): 100 %**: 3542/3542 lines, 1176/1176 branches, 51 handlers, from 1223 tests and 828 integration tests, 2051 in all. F8 added 5 domain tests (`ReplaceTotpSecret`), 4 handler tests (an existing seeded account following its entry's password and secret, nothing changed when it already matches, the refusals), 15 tool tests (`DevAccountsTests`: the generated values pass R15 and R17, differ every time, are written for the API and for Newman, and are never overwritten without `--force`) and 3 integration tests (the start stopped without the file or a password, and the file's accounts signing in). With P1: 3478/3478 lines, 1150/1150 branches, 2024 tests. P1 added 21 domain tests (R36's profile, R18's students, the email's language), 40 handler tests (the six slices of routes 49 to 54, and the stored language winning in `PlaceOrder`'s and `SendPasswordResetCode`'s emails) and 64 integration tests (the four routes' files over HTTP: the profile, the export holding everything and no hash, the deletion refused then allowed with the account, cart and reset gone and the orders, ratings and ledger kept, the student list's search with its wildcards escaped, a deactivated student refused and its session ended; `EfStudentAccountsReaderTests`, `EfAccountRepository.RemoveAsync`, and the six routes in the route matrix, 30 cases). With W4: 3245/3245 lines, 1068/1068 branches, 45 handlers, 1899 tests, from 1138 tests (427 domain, the wallet's ledger, the counter's and the card's top-up ranges and the orders' prices and payment method included, `EmailedCode` on its own included, 57 forecasting with SSA on real ML.NET, the dish shares and the shared backtest, 619 handler (each order handler's charge, refund and refusal, the wallet's three routes and the reports' takings, D66, the two of a top-up by card, D67) and the three emails, API options, the API's CSV format, the TOTP codes against RFC 6238's vectors, the sign-in throttle (R30) and the email settings, message and failures (D55, D56) and the payment settings (D67: a live key refused in every mode), 35 for the Seed and Evaluate tools' options (one checks the seeded lines keep their dishes' prices, D66), SYNTHETIC regimes, SYNTHETIC ratings (two of them seeding a week into a temporary SQLite file) and Evaluate's printed report, outside the coverage scope); with the 661 integration tests (6 of them HTTPS outside Development and Development left as it was, D69, F1; 11 the report readers' own, F4; 1 the model-drift guard, F5; 98 the adapters' and repositories' own, F7; 28 the wallet's, W1: `EfWalletRepositoryTests` (9, the `Version` token and both unique indexes), `OrderPaymentEndpointTests` (9, the ledger in the database after each case) and `WalletLoadTests`, 10 runs; 38 W2's: routes 43 to 45, the takings of routes 17 and 30 over HTTP, `EfWalletHistoryReaderTests` and `EfTakingsReaderTests`, and the three routes in the route matrix) the suite had 1798, and 1799 with W3's (`GetMyOrdersEndpointTests`: a wallet order's payment and its total at its own prices). (With W1: 3036/3036 lines, 984/984 branches, 1721 tests. With F7: 2829/2829 lines, 910/910 branches, 1639 tests. Step F5 reshaped code without changing behaviour: the handlers' named steps, the parameter records, and `Cart`'s one constructor, no longer excluded since `Create` uses it too. At the end of Sprint 7, after its review's fixes: 2786/2786 lines, 908/908 branches, 455/455 methods, 1497 tests. With dish ratings' API, RT1, D65: 2786/2786 lines, 908/908 branches, 1495 tests. With the order's confirmation email, E1: 2676/2676 lines, 868/868 branches, 1424 tests. With the sign-in limit, S1: 2558/2558 lines, 870/870 branches, 1400 tests. With counter staff undoing a mark, #150: 2528/2528 lines, 862/862 branches, 1372 tests. With the forgotten password, PW2: 2498/2498 lines, 850/850 branches, 1347 tests. With changing passwords, PW1: 2361/2361 lines, 806/806 branches, 1280 tests. With the share of a dish, Q1: 2254/2254 lines, 780/780 branches, 1216 tests. With the cart in the database, C1: 2224/2224 lines, 768/768 branches, 1182 tests. With the sign-up email in three languages, L6: 2073/2073 lines, 708/708 branches, 1098 tests. At the end of Sprint 6, after its review's fixes: 2035/2035 lines, 696/696 branches, 1073 tests. With real email through Gmail's API and MailKit, EM1, D55, D56: 2034/2034 lines, 696/696 branches, 1071 tests. With the sign-up code and route 20 retired, EV2: 2023/2023 lines, 696/696 branches, 1031 tests. With the sign-up code beside route 20, EV1: 2041/2041 lines, 704/704 branches, 1044 tests. With dish descriptions and allergens, AL1: 1808/1808 lines, 630/630 branches, 957 tests. With the forecast's accuracy, FA1, D52: 1762/1762 lines, 614/614 branches, 915 tests. With the period report, RP1: 1669/1669 lines, 588/588 branches, 889 tests. With changing an order, R20: 1617/1617 lines, 566/566 branches, 831 tests.) (At the end of Sprint 5: 1466/1466 lines, 506/506 branches after .NET 11, whose C# 15 compiles the `or` patterns in `WorkingDayCalendar.IsWorkingDay` and `GetDemandForecastHandler` into one range check each, D50; 510 before.)
- Scope is set in `tests/coverage.runsettings`: all of `CampusCanteen.Domain` and of `CampusCanteen.Forecasting`, and in `CampusCanteen.Api.Features` the 43 `*Handler` classes plus `DishAvailability` (the R9 rule two handlers share), `OrderedDishes` (the dish check of `PlaceOrder` and `UpdateOrder`) `SeedAccountsStartup` (the seed at startup, covered by the integration tests), `StudentSignUpOptions` (the startup check of R23 and R24's settings), `SignUpCodeEmail` and `PasswordResetCodeEmail` (the two code emails in three languages, D57), `CodeEmail` (how both are written), `OrderConfirmationEmail` (the order's confirmation in three languages, D63) and `TypedCode` (the typed code's check `VerifyRegistration` and `ResetPassword` share). A slice's name must not contain `Request`, `Response`, `Endpoint` or end in `Command`, `Query` or `Handlers`: the exclusions would drop its handler from the report without a word (EV1 renamed `RequestRegistrationCode` to `SendRegistrationCode` for that). Compiler-generated code (record members, async state-machine plumbing) is excluded by attribute.
- Endpoints are covered by the integration tests, not by unit tests.
- Every exclusion is listed here with a one-line reason:

| Excluded | Reason |
| --- | --- |
| `Program.cs` | host and DI wiring only; exercised by the integration tests |
| `Infrastructure/Persistence/Migrations/**` | generated by EF Core (M1's, D23); also marked `generated_code` for the analyzers |
| `HostInfo.Capture` and its CPU lookup (`CampusCanteen.Forecasting`) | reads the real machine; its Windows and Linux branches cannot both run in one test run; marked `[ExcludeFromCodeCoverage]` with that reason |
| `CampusCanteen.Infrastructure` (EF repositories, `EfUnitOfWork`, `DbContext`) | needs a real SQLite database; exercised by the integration tests, and each repository by its own class in `Persistence/` (F7). Measured once with the scope widened (F7): Infrastructure 98.3 % of lines, every repository 100 % of lines and branches |
| `Features/**` endpoints, requests, responses, commands, queries, `<Resource>Handlers.cs` | HTTP binding, mapping and DI wiring; exercised by the integration tests |
| `Api/Common/` (`ErrorHttpMapping`, `RequestErrors`, `CanteenOptions`, `CanteenClock`, `HttpsSetup`, `Auth/`, `Email/`) | HTTP-layer plumbing; `CanteenClock` is used for real inside the handler tests, the rest is exercised by the integration tests (the SMTP adapter against a real SMTP server in the test process, `TestSmtpServer`, D55, and the Gmail adapter against Google's two endpoints answered in the test process, `TestGmailApi`, D56), each email adapter also by its own class in the integration tests' `Common/Email` (F7: Gmail 100 % of lines and branches; SMTP every branch, its two catches that only a race or MailKit itself reaches excepted; the pickup folder every line), and the email settings, message and failures also by unit tests in `Common/Email` |
| `DailyMenu(Guid, DateOnly)`, `PickupSlot(Guid, int)`, `Order(Guid, Guid, DateOnly, DateTime, OrderStatus)` | constructors only EF Core calls (by reflection); marked `[ExcludeFromCodeCoverage]` with that reason, exercised by the integration tests |

Guard clauses the aggregate roots make unreachable (`DailyMenuEntry.ChangeTotal`, `PickupSlot.Change` throwing on a value their own check refuses) are **not** excluded: they are tested directly through `InternalsVisibleTo` for `CampusCanteen.Domain.Tests` only.

### Integration tests (Sprint 2, binding)

- `WebApplicationFactory<Program>` with **in-memory SQLite**: one connection kept open for the test's lifetime and a **fresh database per test**, real HTTP calls.
- Every test asserts the **status code**, the **response body** and the **database state**.
- At least one happy path and one failure per slice; same `Given_When_Then` naming.
- Exception: the parallel load test of R4/R5 (see [§9.3](#93-how-we-prove-it)).
- **Current (Sprint 4): 112 tests in `tests/CampusCanteen.Api.IntegrationTests`**: 68 for the 19 slices (at least one happy path and one failure each), 4 deterministic concurrency tests and the load test's 40 runs (§9.3). `PlaceOrder` has one test per rule it applies (R1, R3, R4, R11, validation first), plus the R11 unique index on its own; every test asserts status, body or error code, and database state. Sprint 5 adds 20 for accounts (D42): register, sign-in (the cookie's `HttpOnly` and `SameSite=Strict` flags too), me (no cookie, a forged cookie, a deleted account), sign-out, and the account seed at startup (a refused entry stops the API). **B2 (roles on every route) brings the project to 242:** `RouteAuthorizationTests` proves R16 on every route against every role (104 cases: 401 without a cookie, 403 for a role the route is not for, the slice reached for the roles it is for, the open routes open); a student cancelling another's order (404), a `studentId` in the body ignored, and a sign-in expiring after 14 days on the test clock. Tests act through role clients (`CreateClientAsAsync(role)`, `CreateStudentAsync()`): a new account per call, signed in through the real route. **B4a brings 277:** the three staff routes in the matrix (119 cases), the staff slices (create, list, change role, deactivate and reactivate, a student or a bad role refused), the administrator's code at sign-in (missing, two steps old, right), a deactivated account refused, a deactivated or re-roled account's session ending at its next request (a deleted account's too: `GET /me` is now a 401, not a 404), and the administrator's seed with and without its secret. **Item 6 brings 282** (R19, D47): a sold-out refusal recorded once with the portions first asked for, none for a dish not on the menu, the report's `turnedAway` leaving out a student served later, and a sold-out dish's forecast weight. **C1 brings 291** (UC-19): the counter's day of orders (two windows and four students in order, a cancelled order and another day's left out, an empty day, a missing or malformed date) and its route in the matrix (5 cases). **RP1 brings 330** (route 30, `GetPeriodReport`): a period with two menus and orders in every status whose figures equal the sum of the day reports, an empty period, the three 400s (a missing date three ways) and a malformed date, and the route in the matrix (139 cases). **FA1 brings 339** (route 31, `GetForecastAccuracy`, D52): the default and an explicit `days` with the scored rows and both metric pairs, not enough history (422), `days` out of range, nothing written to the forecast log, and the route in the matrix (144 cases). **EV1 (D53) brings them to 368:** asking for a sign-up code (202 with the times and only hashes stored, R23's 400, R15's 409, R24's 429 and a renewed code after 60 s, 503 from an SMTP server that cannot be reached), verifying it (201, no sign-in, the password then signs in; a pending sign-up cannot sign in; a wrong code counted; five void it; 15 minutes expire it; 404, 400), the development route (200, 404, 400 in Development, absent elsewhere) and two open routes in `RouteAuthorizationTests` (146 cases). Every test host sends email through the real pickup-folder adapter into a folder of its own (`CanteenApiFactoryBase.MailDirectory`, `LatestCodeFor`). **F7 (Sprint 8, the teacher's MIN-01) brings 98 more, 633 with F1's 6, F4's 11 and F5's 1:** each email adapter and repository has a test class of its own: `GmailApiEmailSenderTests` (20: the token exchange's form, the bearer, the token kept until a minute before its end then asked again on `TestClock`, every refusal and odd answer `Email.SendFailed` with what Google said, a network failure, the timeout, the caller's cancellation), `SmtpEmailSenderTests` (8, against `TestSmtpServer`, now also `RefusingMessages()` and `DroppingTheLineAtQuit()`), `PickupFolderMailboxTests` (7: the folder made, the newest code per address, malformed files skipped), and `EfMenuItemRepositoryTests`, `EfDailyMenuRepositoryTests`, `EfCartRepositoryTests`, `EfAccountRepositoryTests`, `EfOrderRepositoryTests` (63: every method, not-found answers, `DuplicateId`, the unique indexes and the `Version` token as `Concurrency.Conflict`, UTC read back, date ranges, staff only). **W1 (D66) brings 661:** `EfWalletRepositoryTests` (9: the ledger read back, the unique student and reference indexes, two requests spending one wallet), `OrderPaymentEndpointTests` (9: a wallet order charged, changed both ways, cancelled and kept on a no-show and its undo, a low balance and an unknown method refused with nothing stored, no method paid at the counter) and `WalletLoadTests` (ten orders of one student on ten days at once with money for three, 5 runs on each of §9.3's two setups: never below zero, every 201 charged). **W4 (D67) brings 761:** `StripePaymentProviderTests`, `StripeEventReaderTests`, both routes of the top-up by card, `CardTopUpLoadTests` and the fake provider's checkout page (R35 in the table below).
- `CanteenApiFactory` (derived, like `ParallelCanteenApiFactory`, from `CanteenApiFactoryBase : WebApplicationFactory<Program>`, which holds the clock swap, `Clock` and `InDatabaseAsync`; a derived factory only picks its database) opens one `DataSource=:memory:` connection per factory, swaps the app's `DbContext` onto it and its `TimeProvider` for the shared `TestClock` at Mon 2 Nov 2026 09:30 Bucharest (tests move it with `Clock.Advance`). Every test class builds its own factory, so each test starts on an empty database; no fixtures, no static state. The app creates the schema itself by applying the migrations (`MigrateDatabase()`, D23), so every test also proves the migrations build the schema the model expects.
- **The readers' own tests (F4, teacher's review MIN-01):** `Persistence/EfDailyReportReaderTests`, `EfPeriodReportReaderTests` and `EfStudentOrdersReaderTests` (11 tests), and since W2 `EfWalletHistoryReaderTests` and `EfTakingsReaderTests` (4), arrange through the API, then call the reader directly and pin every figure it returns (per day, per dish and per slot; every status, cancels, refusals, ratings on picked-up orders only, the page, the filter and each line's rating) and the SQL commands it sends (`CountedReads`, an interceptor on a `DbContext` of their own: day report 3, period report 4, a student's orders 2, one for an empty answer; a wallet's history 3, the takings 2), so a change to a reader can never add a round trip unseen.
- **The model-drift guard (F5):** `Persistence/ModelMatchesMigrationsTests` asserts that the `CampusCanteenDbContext` the API builds has no change its migrations lack (`Database.HasPendingModelChanges()`). EF Core binds an entity's constructor parameters to its columns by name, so a change to a constructor or a property can change the model without a build error; this test fails first, since only M1 runs `dotnet ef` (D23).
- Tests arrange through the API (`CreateMenuItemAsync`, `PublishMenuAsync`, `PlaceOrderAsync`). The `DbContext` is used to arrange only what the API refuses: a second active order for one student, to prove the R11 index on its own.

### Frontend tests (Sprint 4)

The frontend (D30) has its own two kinds of tests, written with the `frontend-testing` skill; they never replace the API's tests above.

| Kind | Where | What it proves | Today |
| --- | --- | --- | --- |
| **Specs** (Vitest on jsdom, no browser, D33) | `frontend/src/app/**/*.spec.ts` | each helper, store, service and component: what it renders and disables, the request it sends, the message it shows for each refusal; the API is `HttpTestingController`, "today" and the cutoff come from a faked `GET /api/v1/canteen/settings` | 1545 specs in 89 files (77 of them the colour tokens' contrast in both themes, read from `styles.css`; 38 the page map and its guards in `app.routes.spec.ts`: every URL for its role, signed out, another role, the API asked once; 5 every chart builder drawn by the real ECharts in jsdom), about 14 s; statements 99 %, branches 95 % (95.14 %, measured whole on 9 Dec at the accessibility pass, the camera's and decoder's browser code behind their tokens left to the end-to-end test; reported, no gate) |
| **End to end** (Playwright) | `frontend/e2e/*.e2e.ts` | accounts (a student signs up from a page they asked for, after a *Confirm password* that does not match is refused on the page, *Show password* shows what was typed and an email outside the university is refused, with a wrong code first and then the one read from the Development mailbox (D53), cannot open `/manage`, signs out and back in; staff on their page and the administrator on its own, with the authenticator code computed from the development secret (`e2e/support/totp.ts`) and shown with *Show code* before signing in; an account on another kind's page), the administrator's staff accounts (sign in with the code, add an account, change its role, deactivate it, export the list, and it is refused at `/staff/sign-in`) and the forecast log (the default 30 days downloaded as the API's file, a reversed range refused in the section), the student's order lifecycle (on a phone through the ticket page, on a desktop through the menu's side panel; the hero band's portions and sold-out count, a pan's description and allergens, *No allergens listed* and the allergen note once (AL2), and the ticket printed on `?placed=1`), the allergen filter (choosing *Milk* hides the dish listing milk while a dish with none stays with *No allergens listed*, survives a reload, and *Show all* brings both back), an order changed (placed, opened with *Change order*, a dish added back and another added, the window moved, saved, then cancelled so its menu day is given back), the week page's link to a day's menu, the counter (counter staff sign in, see today with its menu and no orders, refresh: with the e2e API's 00:00 cutoff no order for today can exist, so handing out and no-shows are the counter page's specs), the QR ticket (D64: a student's placed order shows its QR code; the counter's *Scan ticket*, fed that code by a stand-in camera, a canvas stream set up before the page loads, reads it with the real `jsQR` and says it is not one of today's orders; finding today's order is the counter page's specs; on the tablet too), the manager's flow (a dish added in Dishes with a description and two allergens pressed as chips, both shown in its row (AL2), and a duplicate refused, a menu published in Menus and refused the second time, its report in Reports with both tables exported and its dishes shown as *Share* (a second dish, made through the API, on the menu: the donut's words give the table's 3 cooked of each, and the form is kept over a reload, D54, CH3), then the same menu in a period ending on its day (RP2) with its day and its dish's totals as rows and both tables exported, the student seeing it with its description and allergens; then Today, Forecast (and its accuracy, FA2: either answer, the empty state on a fresh database), and a dish added and exported, deactivated, reactivated and deleted; a menu published in Menus, listed under *Published menus*, edited in its expanded row (portions changed, a window removed and added back), its *Export CSV* downloaded and read (the file name, the header, its row), and deleted there with the second click; a menu copied to a free day with *Copy to…* (CP1), its deactivated dish left out and said so, both menus listed and then deleted there, and a past day without a menu refused), the languages (D57: Romanian chosen on the sign-in page, `<html lang="ro">` and its words; a student signs up in Romanian with the code read from the Romanian email; the cart kept across a switch to French in Me; then English again, the words read from the translation files by id), the saved cart (D60: a student fills a cart and chooses a window, signs out at once, signs in again and finds the same dishes, total and window), the passwords (R25, R26, PW3: a student signs out, asks for a reset code from *Forgot your password?*, reads it from the Development mailbox, sets a new password and is refused with the old one but signed in with the new; a student changes it on Me after a wrong current password is refused; the administrator resets the password of a staff account it just made, which then signs in with it and changes its own in the rail's dialog; five wrong passwords lock a student's sign-in and the alert's link to a new password lets them in at once, R30; never a seeded account's) and the page map (every URL, links, back and forward, the cart kept across pages; on a desktop the staff rail hidden to its strip, a page opened from it, still hidden after a reload, shown again; *Skip to content* pressed on `/week`, the focus in the content and the page still `/week`) the profile (D68, P2: a student renames themself, hides an allergen on Me, signs out and in and finds it kept by the account, downloads the data file (the account in it, no password hash) and chooses *Română*, the emails' line following; a deletion refused for a wrong password and for money in the wallet, allowed once the counter paid it out, the old sign-in then refused; the administrator finds a student on *Students*, deactivates them (the student's next page asks to sign in again and the sign-in is refused), reactivates them and opens *Profile*), and the accessibility of every page and state (Sprint 7 item 5: axe with the WCAG 2.2 AA rules, no rule disabled, through `e2e/support/a11y.ts`; `accessibility.e2e.ts` opens all 22 routes with a menu and an order to show, on the desktop in English, Romanian, French and the dark theme and on the phone in English; 39 more scans sit in the flows above where a state opens: a field's error, a dialog, the allergen filter, the ticket, an inline editor, a confirmation; and below 1024 px the staff rail opened as a drawer, the page behind it inert, Escape closing it with the focus back on *Menu*) through the real UI, API and SQLite. Everyone signs in through the pages (B3); the test's own request context signs in as the manager through the API only to arrange data. Re-runnable on one database (a new student every test, on a new `@info.uaic.ro` address whose code the test reads from `GET /api/v1/dev/mail/latest-code`, names carry a run id, dates are picked from the API, and the manager's flow, the order change, the allergen filter, the languages, the saved cart, the wallet and the accessibility flow delete the menu they published, so two runs fit in the 14 days a student sees). Three Playwright projects: **desktop** (1600 × 1000) runs all, **phone** (360 × 800, touch) all but the manager's, **tablet** (768 × 1024, touch) the manager's and the counter's (its scan too) | 38 tests, 77 runs and 2 skipped (the drawer's on the desktop, the wide rail's on the phone), green twice in a row on one database |
| **End to end, late run** (Playwright, Sprint 8 item 5) | `frontend/e2e-late/*.e2e.ts`, `frontend/playwright.late.config.ts` | what needs today still open, against an API whose cutoff is 23:59: the manager publishes today's menu with two new dishes through the API (or adds them to today's menu on a database that has one), a student orders both for today through the pages, the counter's *Scan ticket*, fed the ticket's QR code by the stand-in camera (`e2e/support/camera.ts`), finds today's order (its row outlined, *Mark picked up* focused) and hands it out, the student rates one dish up and the other down on the order page (`aria-pressed` and the saved message, R31, D65, scanned by axe), and the manager's period report shows *100 % of 1 rating* and *0 % of 1 rating* under *Liked* and its CSV the *Thumbs up* and *Ratings* counts. It fails at once if today is closed and is skipped after 23:45 | 1 test on the desktop, green twice in a row on one database |
| **Translations** (D57, CI) | `frontend/scripts/check-i18n.mjs`, `npm run i18n:check` | every text marked for translation has a Romanian and a French translation in `frontend/src/locale/`, with the same placeholders as the English | run in CI after the build; the specs and the end-to-end tests run in English, but for the languages flow and the accessibility flow, which opens every page in the three |

`npm run e2e` starts what is not running: the API on a fresh temporary database with `Canteen__OrderCutoffLocal=00:00` (today always closed, the next days always open, whatever the hour) and the dev server. After the run, `e2e/global-teardown.ts` deletes that database, so runs leave nothing in the temp folder.

`npm run e2e:late` (Sprint 8 item 5) is a second run with its own config, `playwright.late.config.ts`, because the servers belong to a config, not a project: the API on another fresh temporary database (`E2E_LATE_DATABASE`, deleted by the same teardown) with `Canteen__OrderCutoffLocal=23:59`, so today is open, and the flows in `e2e-late/`, on the desktop only (today's menu is one per database). It never reuses an API already running, which may close today at another hour: stop yours first. It closes the gap ADR 065 recorded (no end-to-end test could pick up and rate an order).

### Rule → test traceability

| Rule | Domain unit | Handler (fakes) | Integration | Postman |
| --- | --- | --- | --- | --- |
| R1 cutoff 10:00 | 09:59:59 ok, 10:00:00 rejected, summer vs winter offset | ✅ | – | ✅ |
| R2 cancel window | ✅ | ✅ | – | ✅ |
| R3 slot capacity | ✅ | ✅ | two `DbContext`s book the last place | ✅ |
| **R4 stock ≥ 0** | ✅ | ✅ | **deterministic + load test** | ✅ |
| **R5 409 on conflict** | – | simulated conflict + retry | **two `DbContext` tests** (stock, slot, order status) | ✅ |
| R6 no-show timing | ✅ | ✅ | – | ✅ |
| R7 pickup | ✅ | ✅ | – | ✅ |
| R8 restock on cancel only | ✅ | ✅ | ✅ | ✅ |
| R9 publish rules | ✅ | ✅ | – | ✅ |
| R10 forecast is read-only | – | stock unchanged after call | ✅ | ✅ |
| R11 one order per day | – | ✅ | unique index rejects a second order | ✅ |
| R12 menu item name/price | ✅ | duplicate name | – | ✅ |
| R13 item in use | – | ✅ | ✅ | ✅ |
| R14 menu update/delete | ✅ | ✅ | – | ✅ |
| R15 one account per email | ✅ | email taken in other case | ✅ | ✅ |
| R16 roles on every route | – | another student's order | every route × every role (`RouteAuthorizationTests`); counter staff read the day's orders (`GetDayOrders`) | one route per role; the counter's `GetDayOrders` |
| R19 sold out turned away | – | recorded on `SoldOut` only, with the portions asked; the weight counts it | one row for a retry; report leaves out a student served later; forecast weight | the report's `turnedAway` after a refusal |
| R20 change an order | ✅ (kept line ids, all-or-nothing) | grow, shrink, swap, window, unchanged, sold-out extra, retry | stock, bookings, lines and the order's `Version` after each case; another student's order | every reachable code (`Orders/UpdateOrder`) |
| R21 dish description | ✅ (trimmed, 300 ok, 301 refused, the dish kept) | create, update keeps, replaces, clears; too long | stored, kept, cleared; too long stores nothing | `DescriptionTooLong` on create and update |
| R22 dish allergens | ✅ (`AllergenList`: the 14 in order, any case, twice once, unknown names; flags outside the list) | names in order; unknown refused; update keeps, replaces, clears | the JSON names, the stored flags; unknown stores nothing | names in the list's order; `UnknownAllergen` on create and update |
| R23 university email | ✅ (case, spaces, a subdomain, another domain, two domains) | refused before anything is hashed or sent | 400 and nothing stored or sent | another domain and a subdomain refused |
| R24 verified sign-up | ✅ (`PendingRegistration`: times, renew after the wait only, the order of the refusals, the 5th wrong void) | send before save; renew; a wrong code saved; email taken meanwhile; every save and store failure | 202, 429, renewed, 503; 201 and sign-in after, not before; counted, void, expired, 404 | every reachable code; the code read from the development route |
| R25 the forgotten password | ✅ (`CheckEmail`; `PendingPasswordReset`: times, renew after the wait only, the order of the refusals) | only a student gets a code, the same success for an unknown, staff or administrator email, nothing within 60 s, renew, a refused send or a lost save still a success; reset: the request first, an unknown email, a manager and no reset all `CodeWrong`, a wrong code saved, expired, void after 5, every store failure; both emails in three languages, the subject ending with the code | 202 with no body for each kind of email and nothing stored for the others; renewed after 60 s; a closed SMTP port still 202; 204, the old password refused, the new one signs in, another session ends, no sign-in; counted, expired, `CodeWrong` for the others; the route matrix | every reachable code; the code read from the development route; five wrong codes void a second code |
| R26 passwords changed | ✅ (`CheckPassword` at 7, 8, 128, 129; `SetPassword` a new stamp; `ResetStaffPassword` staff only, nothing changed otherwise; `PendingPasswordReset` for R25) | change: the new one first, the current one, the administrator's secret kept, every failure; reset: staff only, unknown, every failure; sign-in returns the stamp | 204; two sessions of one account, the other ends and this one stays; the old password refused and the new one signs in; 404 for a student and an administrator; nothing stored on a refusal; the route matrix | every reachable code, on the staff account made that run (never a seeded one) |
| R27 undo order mark | ✅ (`Order.UndoMark`: picked up and no-show → placed, placed and cancelled → 409, day before and after → 422, mark again after undo) | picked up → placed, unknown → 404, placed → 409, update and save failures | 204 (picked up and no-show), route 27 and day report updated, stock and slot unchanged, another day → 422, placed/cancelled → 409, unknown/malformed → 404, `RouteAuthorizationTests` | unknown → 404, placed and cancelled → 409, student → 403 |
| R28 the cart | ✅ (`Cart`: the shape, empty, replaced all-or-nothing) | new, replaced, emptied, past days removed, every refusal before any change, more than is left kept, the retry; `PlaceOrder` removes only that day's, a refused order keeps it | stored, read on another sign-in, another student's unseen, closed day empty, every code, a null line; two first saves at once (`SaveCartLoadTests`); `PlaceOrder` removes it | every reachable code; the last save won; an empty save and a placed order remove it |
| R29 the share of a dish | ✅ (`MaxPerOrder` at the edges: 5, 10, 14, 40 cooked, the minimum of 1, 100 %; it follows a new total; `CheckShare` at and above, a dish off the menu left to the menu, nothing changed) | at the share, above it (nothing reserved, no refusal recorded), the minimum of 1, another share in the settings; a change above it, an older order above it kept unchanged, refused when another dish changes, accepted brought within it, a raised total; a cart above it; `maxPerOrder` on routes 8 and 9 | at and above on `PlaceOrder`, above on `UpdateOrder` and `SaveCart`, `maxPerOrder` on route 9; stock tests set the share to 100 % (`WholeDishShare`) | above on each of the three; `maxPerOrder` on route 9; sold out reached within the share on one-portion dishes |
| R30 the sign-in limit | ✅ (`TooManySignIns`: the whole minutes in the message, the wait carried as `RetryAfter`; no other error carries one) | `SignInThrottle`: 4 open, 5 locked for the window, the window sliding, more than the limit, another spelling of the email, cleared, an address with many emails, a blank email, no known address, the sweep; `SignIn`: the right password refused, a success clears, the lock ends, an unknown email and the administrator's code count; `ResetPassword` lifts it, a failed save or a wrong code does not | 429 with `Retry-After` and no cookie, the right password refused then accepted 15 minutes on, another email unaffected, the address's limit with many emails, a reset lifts it | ✅ (a per-run unknown email) |
| R31 rating a dish | ✅ (`DishRating`: new ratings, one changed in place and none added, day 0 and day 7 open, day 8 closed (a change too, kept), placed, no-show and cancelled refused, a dish not on the order changing nothing, every malformed request, `IsOpen`) | added and stamped, changed, the days at the edge, not picked up, a dish not on the order, another student's and an unknown order, the request first, the retry on a conflict once, a second conflict and another failure returned; `GetMyOrders`' `canRate` by status and day; the period report's share, `null` with no rating | 204 and the rows, replaced, day 7 and day 8, 409, 400 per code (a `null` rating `Request.Malformed`), another student's 404, ratings deleted with their order; route 16's `liked` and `canRate`; route 30's counts only for the period's orders; a double tap on a file and on shared-cache memory (5 runs each) leaves one rating | ✅ (every code but those needing an order picked up today: the happy path, `DishNotOnOrder`, `RatingClosed`) |
| R32 the price and the method | ✅ (`Order`: each line's price, the total, `AtCounter` when none, `ParsePayment` in any case and refusing a number, `TotalAfter` keeping a kept dish's price, `Change` keeping the method) | the line takes the dish's price of now and keeps it; `payment` and `total` in the answers; an unknown method refused before the menu is read | the 201's `payment`, `total` and `unitPrice` and the stored line price; no method paid at the counter with no wallet opened; an unknown method 400 | the happy path's `payment`, `unitPrice` and `total`; an unknown method 400 |
| R33 a wallet never below zero | ✅ (`Wallet`: top-up, charge, exactly the balance, one cent short, refunds never above the charge, refund all, payout, the references `order:{id}:{n}`, local instants refused) | `PlaceOrder` charges in its save, refuses a short or missing wallet before reserving; `UpdateOrder` charges or refunds the difference, refuses a short one before anything moves, a moved window moves no money; `CancelOrder` refunds all; a missing wallet and a failed mark returned | the ledger after a charge, a change both ways, a cancel, a no-show and its undo; a short balance and no wallet 422 with nothing stored; `EfWalletRepositoryTests` (the token, both unique indexes); `WalletLoadTests` (ten orders racing for money for three, 5 runs on each setup) | an empty wallet 422; in `Wallets` a top-up, an order paid from the wallet and its charge read back |
| R34 the counter's top-up and payout | ✅ (`TopUpRange`: both ends, a cent outside each, a third decimal, none) | the email first, then the range, then the student (an unknown email and a staff account not found); the first top-up opens the wallet; a payout empties it, none or empty refused; a conflict retried once, a second one and a failed mark returned; the takings per day and summed | the 201 and the ledger's entry by the counter, two top-ups in one wallet, each refusal with nothing stored; the 200 and the wallet at 0, a second payout 422; route 43's page newest first with each charge's order and date; the takings of a day with every way money moves (top-ups not counted) | every code of routes 43 to 45; the reports' takings all zero on the folder's own day |
| R35 a top-up by card | ✅ (`TopUpRange.Card`: both ends, a cent outside each; `Wallet.TopUpByCard`: the same checkout twice refused, another one added, no amount, no checkout) | the range before the provider is asked; its refusal returned; a paid checkout opens or adds to the wallet; the same twice once; a bad signature, nothing to credit, no such student or a staff account credit nothing; a conflict retried once, a second one returned | `StripePaymentProviderTests` (Stripe's library against `TestStripeApi`: the whole form sent, every refusal, odd answer, timeout and network failure, no key in the log), `StripeEventReaderTests` (signatures that are none, another secret, a changed body, 5 minutes and a second; live, unpaid, another currency or amount, no metadata), both routes over HTTP with signed events and no cookie, `CardTopUpLoadTests` (one event 8 times at once, 5 runs on each setup: credited once), the fake's page, the settings the API refuses to start with | every code of route 46 but `Payment.Unavailable`; the checkout page paid twice and credited once; three wrong signatures on route 47 |

---

## 12. Sprint plan

Sprints are **one week** long and run back to back from **Thursday to Thursday**. The one exception is **Sprint 5, which lasts two weeks** because an exam week falls inside it.

- **Sprints 0–2 are set by the teacher.** Their requirements are binding, like the brief, and are summarised below.
- **From Sprint 3 the team plans its own sprints.** At the start of each sprint we pick work from the [brief backlog](#brief-backlog-not-yet-assigned-to-a-sprint) and add the sprint here with its goal, scope, owners and deliverables. The brief stays binding; how we reach it is our choice.
- **When a sprint changes our plan,** the rest of this README is updated in the same PR.
- **Calendar:** Sprints 0–5 start on 8 Oct 2026 + *N* weeks. From Sprint 6, after the two-week Sprint 5, Sprint *N* starts on 8 Oct 2026 + (*N* + 1) weeks. Each sprint ends when the next one starts.
- **Final presentation:** around **February 2027** (exact date to be announced). Sprints continue weekly until then; any break is recorded in the table below.

| Sprint | Topic | Start | End | Status |
| --- | --- | --- | --- | --- |
| 0 | Team, project choice, full plan in this README, private repository | Thu 8 Oct 2026 | Thu 15 Oct 2026 | Done |
| 1 | Domain, in-memory repositories, CRUD vertical slices | Thu 15 Oct 2026 | Thu 22 Oct 2026 | Done |
| 2 | CQRS, unit and integration tests, generated from our own Claude skills | Thu 22 Oct 2026 | Thu 29 Oct 2026 | Done |
| 3 | Orders, the two read slices, the hard rule proven, CI | Thu 29 Oct 2026 | Thu 5 Nov 2026 | Done |
| 4 | The AI module (baseline, SSA, the forecast log, the Evaluate tool) and the frontend in scope, tested, in CI and redesigned | Thu 5 Nov 2026 | Thu 12 Nov 2026 | Done |
| 5 | The UI overhaul for every role and for phones (D43), accounts and sign-in (D42), SSA tuned against the baseline, a per-dish forecast, schema migrations, sold-out demand counted, the hard-rule Postman demo, the counter staff's screens and published menus edited and deleted in the UI (both added 25 Nov) (two weeks: an exam week falls inside it) | Thu 12 Nov 2026 | Thu 26 Nov 2026 | Done |
| 6 | The move to .NET 11 and ML.NET 6 (D50, added 30 Nov by the teacher), students change an order, the UI after the teacher's feedback of 30 Nov (tables for records, charts for statistics, a WOW factor and CSV exports, D51; first of the open items), passwords shown on request with a confirm field and a staff rail that hides (added 1 Dec, before the items left), menus copied, the forecast's accuracy, reports over a period, dish descriptions and allergens (D49), the counter refreshing itself, then M1's items of 2 Dec: student sign-up with a verified university email (D53), each chart's form chosen by the viewer with pies (D54) and the sign-up code sent to a real inbox (D55, through Gmail's API since D56) | Thu 26 Nov 2026 | Thu 3 Dec 2026 | Done |
| 7 | The UI in Romanian, English and French (D57), forgot and change password (D58), counter staff undo a mark (D59), students hide dishes by allergen, an accessibility pass (WCAG 2.2 AA), the review; added 7 Dec: a limit on wrong sign-ins (D62), an order confirmation email (D63), a QR code on the ticket (D64), dish ratings (D65) | Thu 3 Dec 2026 | Thu 10 Dec 2026 | Done |
| 8 | Payments: a prepaid wallet or paid at the counter, topped up at the counter and by card in Stripe's test mode (D66, D67); a profile and the student's own data (D68); SYNTHETIC ratings in the seed, ratings beside the manager's dishes and forecast, an end-to-end test that rates a dish, the presenting guide for Sprint 7; every finding of the teacher's review of 10 Dec fixed (D69: HTTPS, frontend lint, dependency scanning, credentials, the docs split, tests and refactors); notifications if time allows, else Sprint 9 | Thu 10 Dec 2026 | Thu 17 Dec 2026 | In progress |
| – | **Final presentation** | ~February 2027 | | |

### Sprint 0: Team and plan

**Teacher's requirements (summary)**

- A team of 4–5 people.
- A detailed plan of how we will handle the project until the end, with diagrams and use cases.
- A **private** GitHub repository, with the teacher (`florinolariuip`) given access.
- All of the above documented in this README.

**How it maps to our plan**

- Team of 5 and their responsibilities: [§2](#2-team-and-responsibilities).
- Project chosen from the brief: **CampusCanteen** (project 3).
- The plan is this README: scope (§3), domain model and state machine diagrams (§4), rules (§5), use case diagram and detailed use case (§6), API (§7), architecture diagrams (§8), the hard rule (§9), the AI module (§10), testing (§11), sprints (§12), workflow (§13), risks (§14) and decisions (§15). It stays a living plan and is updated every sprint.

**Deliverables**

- [x] Team of 5 formed
- [x] Project picked: CampusCanteen
- [x] Plan with diagrams and use cases in this README
- [x] Repository `IntCommandNew/campus-canteen` is private
- [x] `florinolariuip` added as a collaborator

### Sprint 1: Domain, in-memory repositories, CRUD slices

**Teacher's requirements (summary)**

1. **Domain.** Implement the domain classes and their relationships. Entities have identity (`Guid Id`); value objects are immutable `record`s. At least one one-to-many and one many-to-many relationship (through a join entity). State stays valid from the inside: validate in constructors and methods, `private set`, never expose a mutable collection (`IReadOnlyList<T>`). The domain lives in `Domain/<Aggregate>/` and does not depend on ASP.NET.
2. **Repositories** for two resources. One interface per resource, next to its domain class, with `Add`, `GetById`, `GetAll`, `Update`, `Delete`. Implemented in `Infrastructure/` with an in-memory `ConcurrentDictionary<Guid, T>` (no EF Core, no files) and registered as **Singleton**. A missing item must not crash the app (null or a result type, used consistently); a duplicate `Id` is rejected; `GetAll` returns a snapshot.
3. **Vertical slices** for the CRUD operations, one folder per use case with its own request, response and route; a `<Resource>Endpoints.cs` with `MapGroup` calls each slice's `Map`. Endpoints depend on the repository interface, never on the in-memory class. No business rules in endpoints. `TypedResults` with 201 + `Location`, 200, 204, 400, 404.
4. **Deliver:** the Git repository link; a Postman collection with **at least 3 requests per slice** (happy path, 404 or 400, one more edge case); 3 lines in the README on how to run the API and import the collection ([§17](#17-getting-started)).

**How it maps to our plan**

- The two resources are **MenuItems** and **DailyMenus**. `CreateMenuItem` and `PublishDailyMenu` are the *Create* slices; the other 8 CRUD slices are new.
- Relationships: see [§4](#relationships-sprint-1-requirement). All three aggregates are modelled this sprint, including `Order`, even though it has no repository yet.
- A missing item is `Result<T>` with `NotFound` everywhere; repository interfaces are `async` already (see §8.1), so Sprint 2 changes no slice.
- Rules that fit inside one aggregate (R9 shape and stock, R12 name and price, `PickupWindow`/`Price` validation, R14 "not below what is ordered") go into the domain now; "one menu per date" is enforced by the repository. Rules that need other aggregates or the clock policy (R9 inactive items, R12 unique name, R13, R14 cutoff lock and "menu has orders") need handlers and arrive in Sprint 2.
- Every route is versioned under `/api/v1` (D17).
- `GetDailyMenu` (by date, a brief slice) was built in this sprint too, since it shares everything with the CRUD slices.

**Who does what (proposal)**

| Member | Work |
| --- | --- |
| M1 | Solution skeleton and projects, `Result<T>`/`Error`, `MenuItem` + `Price`, `IMenuItemRepository` + in-memory implementation, `CreateMenuItem`, `UpdateMenuItem`, `DeleteMenuItem`, the 3 README lines |
| M2 | `DailyMenu`, `DailyMenuEntry`, `PickupSlot`, `PickupWindow`, `IDailyMenuRepository` + in-memory implementation, `PublishDailyMenu`, `UpdateDailyMenu`, `DeleteDailyMenu` |
| M3 | `Order`, `OrderLine`, `OrderStatus` and the state machine (domain only), `GetDailyMenuById`, `GetDailyMenus` |
| M4 | Postman collection structure and `local` environment, shared request conventions, collection-level checks on `ProblemDetails` |
| M5 | `GetMenuItemById`, `GetMenuItems`; starts Spike A ([§16](#16-verify-before-building)) |

Every slice owner writes the ≥ 3 Postman requests for their own slices. The work is tracked as issues **#1–#19** in the `Sprint 1` milestone, each with its owner (assignee), reviewer, acceptance criteria and dependencies.

**Deliverables**

- [x] Repository link
- [x] Domain for the 3 aggregates with the required relationships
- [x] In-memory repositories for MenuItems and DailyMenus, Singleton in DI
- [x] 10 CRUD slices behind `MenuItemsEndpoints.cs` / `DailyMenusEndpoints.cs`
- [x] Postman collection, ≥ 3 requests per slice
- [x] 3 README lines: run the API, import the collection

### Sprint 2: CQRS and tests, generated from our own Claude skills

**Teacher's requirements (summary)**

- **No code is written by hand.** Every line of production and test code is generated by Claude using a skill we wrote. We may edit `SKILL.md` files and re-run; we may **not** hand-edit generated code. If the output is wrong, we fix the skill and generate again.
- `PROMPTS.md` logs what we asked, which skill ran, what we changed in the skill and why, including **before/after evidence** of a skill improved after bad output.
- A skill is `.claude/skills/<skill-name>/SKILL.md`: a YAML header (`name`, `description`: what it does and when to use it), then Markdown with rules, naming, folder layout and a small example of the expected output.
- Skills, in this order:
  1. **`cqrs`:** Create/Update/Delete become commands, GetById/GetAll become queries; one folder per use case (command or query, handler, request/response, endpoint); hand-written handlers behind small interfaces, resolved through DI, no mediator; handlers return a result type for expected failures and never throw for them; endpoints only map the result to HTTP; queries never change state.
  2. **`efcore-sqlite-repositories`** (persistence for the integration tests): replace the in-memory repositories with EF Core + SQLite implementations of the same interfaces; no slice or handler may change.
  3. **`unit-testing`:** xUnit + FluentAssertions 7.*; naming and practices as in [§11](#11-testing-strategy); 100 % coverage of the domain and handlers, measured, with every exclusion justified; endpoints are covered by integration tests.
  4. **`integration-testing`:** `WebApplicationFactory<Program>`, in-memory SQLite with one connection open per test and a fresh database per test, real HTTP; every test asserts status, body and database state; at least one happy path and one failure per slice.
  5. **`code-review`** (last): read-only; returns one Markdown table `# | File:Line | Severity | Category | Problem | Proposed fix`; every row cites a real file and line; severities defined (for example Critical / Major / Minor); fixed categories (slice boundaries, CQRS violations, domain invariants, test quality, naming, error handling); rows sorted by severity; a one-line summary with counts first; says so when it finds nothing instead of inventing problems. Run on our repo **and** on a classmate's repo.
- **Deliver:** the code, `.claude/skills/` with all five skills, `PROMPTS.md`, the coverage report, `REVIEW.md` (our table and the classmate's), and 5 README lines on running the tests and getting the coverage report ([§17](#17-getting-started)).
- **Grading:** skill quality (clear description, specific rules, an output example); generated code follows the skills; 100 % domain and handler coverage with real assertions; independent SQLite integration tests that pass; an accurate review table; evidence of an improved skill.

**How it maps to our plan**

- `cqrs` turns the 10 Sprint 1 CRUD slices into commands and queries and introduces `ICommandHandler`/`IQueryHandler` and `IUnitOfWork` (in-memory no-op), so the next skill changes no handler. R12 (unique name), R13 and R14 move into the handlers here.
- `efcore-sqlite-repositories` adds the `DbContext`, configurations, `EnsureCreated` at startup (migrations come later, D23) and the automatic `Version` token ([§9.2](#92-design-notes-for-sqlite)), and removes the in-memory repositories from DI.

**Teacher feedback on Sprint 1, fixed in this sprint**

The feedback named two problems: ids were not initialised correctly, and cyclomatic complexity is too high. Both are fixed through the skills, so the fix is also part of the generated code.

| Problem in the Sprint 1 code | Fix | Carried by |
| --- | --- | --- |
| `MenuItem`'s id is created by the endpoint and passed into `MenuItem.Create(id, …)`; every other entity creates its own | Every entity creates its id inside its own factory; `MenuItem.Create` takes no id, so `MenuItem.IdRequired` disappears (D21) | `cqrs` |
| Ids are random v4 GUIDs (`Guid.NewGuid()`): unordered, they fragment database indexes | `Guid.CreateVersion7()`: time-ordered GUIDs (D21) | `cqrs` |
| EF Core treats a client-set `Guid` key as "already saved", so a new dish added to a loaded menu would be sent as an `UPDATE` and fail | `ValueGeneratedNever()` on every key in the EF configurations (D21) | `efcore-sqlite-repositories` |
| `DailyMenu.Update` has a cyclomatic complexity of **18** (measured with CA1502); `Publish`, `Order.Place` and `UpdateMenuItemEndpoint` are at 8 | No method above **10** (D22). `Update` is split into small private steps; the "create each child, stop at the first error" loop becomes one helper; endpoints call one handler and map the result; the `isActive` decision moves into the domain | `cqrs` |
| Nothing stops complexity from growing again | `CodeMetricsConfig.txt` sets CA1502 to 10 with the rule as a build error, so a method above 10 fails the build | repository configuration, set before the skills run |

Also carried by `efcore-sqlite-repositories`: a unique index on `DailyMenu.Date` (replacing the in-memory lock), and a value converter so `DateTime` values read from SQLite are UTC (the `Order` methods reject any other kind).
- Our test conventions in §11 are written to match this sprint; the `unit-testing` and `integration-testing` skills encode them.
- The skills-only rule and the `PROMPTS.md` log are required **for this sprint only**. Later sprints may keep using the skills, but nothing forces it (D20).

**Who does what**

| Skill | Owner | Reviewer |
| --- | --- | --- |
| `cqrs` | M2 | M5 |
| `efcore-sqlite-repositories` | M1 | M3 |
| `unit-testing` | M3 | M1 |
| `integration-testing` | M4 | M2 |
| `code-review` | M5 (also coordinates the run on a classmate's repo) | M4 |

The skill owner runs their skill, logs each run in `PROMPTS.md` and fixes the skill, not the code, when the output is wrong. The skills must be written and run in the order above.

**Deliverables**

- [x] `.claude/skills/` with the 5 skills
- [x] Generated CQRS code, EF Core repositories, unit and integration tests, all green (Sprint 2 baseline: 225 tests)
- [x] Coverage report: 100 % domain and handlers, exclusions listed in §11 (committed in `coverage/report/` until Sprint 5; since D46 built locally and in CI)
- [x] `PROMPTS.md` with at least one before/after skill improvement (5)
- [x] `REVIEW.md`: the `code-review` table and how each finding was resolved
- [x] 5 README lines: run the tests, get the coverage report
- [x] Sprint 1 feedback fixed: ids created by every entity's own factory with `Guid.CreateVersion7()`, no method above complexity 10 (highest is now 7, was 18)

### Sprint 3: Orders, reads and proofs

*Planned as we went (the team took the next items from the backlog and wrote this section at the sprint's end).*

**Goal:** the whole student order lifecycle and the two remaining read slices, with the hard rule proven under load and every PR checked by CI.

**Scope delivered:**

| Area | What | PRs · decisions |
| --- | --- | --- |
| Orders | `PlaceOrder`, then `CancelOrder`, `MarkPickedUp`, `MarkNoShow` and the one retry after a lost race; review fixes: the request is validated first (`Order.CanPlace`), no dead `Location` header, coverage back to 100 %, the Postman order folder rebuilt | #35, #36, #37 · D24 |
| Reads | `GetMyOrders` over `IStudentOrdersReader` (paged, newest first); `GetDailyReport` over `IDailyReportReader`, with the D6 demand rule as one query the forecast will reuse | #40, #41 · D27, D28 |
| Hard rule | Deterministic two-`DbContext` tests and a load test (20 students, 5 portions, 40 runs); the load test found a 500 under parallel load, fixed by turning SQLite connection pooling off; Spike B done | #42 · D29 |
| CI | `.github/workflows/ci.yml` (build, style, clock check, tests with the 100 % gate, Newman twice), a required check on `main` | #43, #44 |
| Skills | A *Context* section in every skill, the Sprint 1 → 2 parts removed, a new `postman-newman` skill and the collection brought up to it (14 missing error codes) | #38, #39 · D26 |
| Process | M1 may merge their own PRs; skills for the important work only, `PROMPTS.md` as the log of skill lessons, a `REVIEW.md` entry at every sprint end | #37, #38 · D25, D26 |

**Who:** as in §2: the order commands M3 (place, cancel) and M4 (pickup, no-show), `GetMyOrders` M1, `GetDailyReport` M4, the Postman collection M4, the hard-rule proof and Spike B M3 with M1, CI and the skills M1.

**Deliverables**

- [x] `PlaceOrder`, `CancelOrder`, `MarkPickedUp`, `MarkNoShow`, `GetMyOrders`, `GetDailyReport`, each with unit, integration and Postman tests
- [x] Hard rule proven: deterministic tests and a load test, repeated on two database setups (§9.3, steps 1 and 2)
- [x] CI on every PR, required on `main`
- [x] 350 tests, coverage 100 % (876/876 lines, 304/304 branches), Newman 308/308 twice on one database
- [x] Sprint-end `code-review` entry in `REVIEW.md`: 1 Critical, 1 Minor, both taken into Sprint 4

### Sprint 4: The AI module and the frontend

*Planned at the end of Sprint 3 and written up at its end (the work outgrew the plan: SSA and the evaluation came forward from Sprint 5).*

**Goal:** the brief's AI module end to end, `GetDemandForecast` with SSA, its baseline fallback, the forecast log and the evaluation against "the same weekday last week", on a **SYNTHETIC** history; the Sprint 3 review's findings fixed; and the frontend (#45) part of the project (D30): working against the API, tested and built in CI.

**Scope delivered:**

| Area | What | PRs · decisions |
| --- | --- | --- |
| Review fixes | Sprint 3's findings: a `Version` token on `Order`, one base class for the test hosts | #46 |
| AI module | Spike A; the `ml-forecasting` skill; `CampusCanteen.Forecasting`; `GetDemandForecast` on both routes with the forecast log; SSA fitted on fresh data in every request, with Intel OpenMP from NuGet so it runs on Linux; the Evaluate tool and run 1 (SSA 39.5 vs baseline 17.4 MAE, so the baseline is served) | #52, #53, #55, #62, #63 · D35, D36, D37, D38, D40 |
| SYNTHETIC history | The Seed tool through the domain; each pickup window later sized from its planned orders | #54, #60 |
| Frontend | In scope and walked through, its problems fixed; settings from the API (cutoff, today, pickup windows) and the unread R11 flag removed; Angular 22; Vitest and current defaults; the forecast panel; `angular-frontend` and `frontend-testing` skills; then the design review's usability fixes and a design of its own with the `frontend-design` skill (the meal ticket, bundled fonts, the report's own date, the forecast in the publish panel, keyboard focus) | #45, #47, #48, #49, #50, #58, #61, this PR · D3, D4, D30–D33, D41 |
| CI | A frontend job, run in the Playwright image; short artifact lifetimes; end-to-end runs delete their database | #51, #57, #59 · D34, D39 |
| Docs and skills | An ADR for every decision, the PlaceOrder guide folded into UC-04, stale docs fixed; Anthropic's `frontend-design` skill and a first UI critique; this sprint's review | #56, #64, this PR |

**Who:** as in §2: the forecasting port, Spike A, the Seed tool, `GetDemandForecast`, SSA and the Evaluate tool M5; `WorkingDayCalendar` M2; the series source, the review fixes, the skills and the ADRs M1; the forecast's Postman requests M4; the frontend M3 (#45), its fixes, the forecast panel and CI M1.

**Deliverables**

- [x] Both Sprint 3 review findings fixed, their *Resolution* rows filled
- [x] Spike A answered in §16 (D35); the `ml-forecasting` skill; the Train tool dropped (D36)
- [x] `GetDemandForecast` on both routes, one `ForecastLogs` row per request; the SSA forecaster (D36, D35, D40); the Evaluate tool and run 1 in §10.6
- [x] Seed tool: a reproducible SYNTHETIC history, pickup windows sized from the plan
- [x] Frontend in scope (D30): settings from the API (D31, D3), Angular 22 (D32), Vitest (D33), the forecast panel, two skills, 82 specs and 3 end-to-end tests, built in CI in the Playwright image (D39), artifacts kept briefly (D34)
- [x] An ADR for each decision, linked from §15
- [x] Anthropic's `frontend-design` skill installed and a first UI critique
- [x] The critique's usability findings fixed and the UI redesigned with that skill (D41): the meal ticket, bundled fonts, the report's own date, the forecast in the publish panel, one picture per dish, keyboard focus; 92 specs and 3/3 end to end; screenshots before and after
- [x] Sprint-end `code-review` entry in `REVIEW.md`: 0 Critical, 0 Major, 1 Minor, fixed in the same PR
- [x] Re-review after the redesign (the sprint was reopened for it): 0 Critical, 0 Major, 1 Minor (the meal ticket's chosen-window block had no spec), fixed in the same PR
- [x] 415 tests, coverage 100 % (1096/1096, 360/360), Newman 127/337 twice, 94 specs, 3/3 end to end

### Sprint 5: A new UI for every role, accounts, a sharper forecast, and the data behind it

*Re-planned after the frontend usability fixes and the redesign were done in Sprint 4 (D41); mobile support and more backend and AI work take their place. Two weeks long, 12 to 26 Nov 2026, because an exam week falls inside it; every later sprint starts one week later. Re-planned again on 23 Nov: M1 put a full UI overhaul first (it takes in mobile support) and brought accounts into scope (D42), keeping every other item. Items 9–11 were added on 25 Nov, once items 1–7 were done; every item was done by the sprint's end.*

**Goal:** a UI that reads as a canteen at a glance, works on phones and has room for every role (D43); everyone signs in with a role (D42); the forecast earns its place (SSA tuned against the baseline) and grows towards the brief's "per dish"; the backend gets real schema migrations and records the demand a sold-out dish turns away; the hard rule is shown live in Postman.

**Scope:**

1. **The UI overhaul** (D43, *the serving line*; replaces D41 and D30's desktop-only limit, and takes in the earlier mobile item): researched and directed with the `impeccable` and `ux-designer` skills (`PRODUCT.md`, the direction contract in `.impeccable/surfaces/app.md`); new tokens, type and light and dark themes; a page map for the four roles with sign-in and register pages, built as routed pages; students phone first from 360 px with a bottom bar and the ticket in thumb reach, the manager desktop first, usable on a tablet; motion through View Transitions; `DESIGN.md` written from the built design; the `angular-frontend` and `frontend-testing` skills updated, and the end-to-end flows run on a phone viewport too.
2. **Accounts and roles** (D42, supersedes D10): students register, the other roles are seeded; sign-in pages by role, the administrator with extra sign-in data; roles enforced on every route; the signed-in student replaces the `studentId`. Its schema change is a migration M1 creates, so it follows item 5.
3. **SSA tuned with the Evaluate tool** (AI): rank and window become settings the tool can vary; each variant is a run in §10.6, also on a second seed with a regime change; `Ai:Provider` becomes `MlNet` only if SSA wins, either way with an ADR.
4. **Per-dish forecast** (AI, the D5 stretch goal): a design decided first (a dish's own series has gaps on the days it is not served, so a share of the day's total is the likely route), then the API's answer per dish, display only (R10).
5. **Schema migrations** (backend, D23): EF Core migrations replace `EnsureCreated`, so a schema change no longer means deleting `canteen.db`; M1 creates them personally (the project rules deny `dotnet ef` to Claude).
6. **Demand a sold-out dish turned away** (backend, the censored-demand pitfall of §10.7): `PlaceOrder`'s `DailyMenu.SoldOut` refusals counted per dish and day, shown in the day report, and available to the forecast's evaluation.
7. **The hard-rule Postman demo** (§9.3, step 3).
8. **Sprint-end `code-review` entry.**
9. **The counter staff's screens** (added 25 Nov 2026, from the backlog, once items 1–7 were done): a query of the day's orders for counter staff (`GetDayOrders`), then the `/counter` page that finds an order by window or name and marks it picked up or a no-show through the existing `MarkPickedUp` and `MarkNoShow`.
10. **The end-to-end flake** (added 25 Nov 2026): a phone accounts test failed once in a full run during item 6; find the cause and fix it, or record what was tried.
11. **Published menus edited and deleted in the UI** (added 25 Nov 2026, once items 9 and 10 were done): the last slices the UI did not reach (§8.5 *Not in the UI yet*), `UpdateDailyMenu` and `DeleteDailyMenu`, on the manager's Menus page: delete a menu, then edit one (portions, window capacities, dishes and windows added or removed). The API and its rules exist (R14, with tests and Postman requests); this is UI work only, and every R14 refusal shows the API's message.

Items 1 and 2 were built step by step, one PR each, from a step plan (steps A1–A5 and B0–B4b; item 5 is step B0); items 9 and 10 from another (steps C1, C2 and F1), and item 11 from a third (steps E1 and E2), before item 8. The plans are local working notes since D48; the deliverables below, with their PRs, are the progress record. Every other item ships as its own PR; whatever is unfinished on 26 Nov moves to Sprint 6 whole (risk 7).

**Who:** planned as in §2: the overhaul M3, with M1; accounts M1; SSA tuning and the per-dish forecast M5; the migrations M1; the sold-out counts M4 (reporting), with M3 (ordering); the Postman demo M4, with M3; the review M5. **As done:** M5 did items 3 (the SSA tuning sweep) and 7 (the live hard-rule demo); M1 integrated them (D46, and the rank re-run after ML.NET was found ignoring it) and built the rest with Claude: items 1, 2, 4, 5, 6 and 9–11, and the review (item 8), each PR reviewed before merging. §2's ownership table is unchanged.

**Deliverables**

- [x] Two design skills installed, `impeccable` and `ux-designer` (#69); `PRODUCT.md`, the direction, D42, D43 and the step plan (this re-plan)
- [x] The UI overhaul in the D43 design: light and dark, every role's page map, students on phones (360 px and up), the manager on tablets; `DESIGN.md`; specs and end-to-end tests on a phone viewport too (A1 #74, A2 #75, A3 #79, A4 #80, A5 the finish review and `DESIGN.md`)
- [x] Accounts and roles (D42): register, sign-in by role, roles on every route, with tests, Postman requests and the ADR completed (B1 #72, B2 #73, B3 #76, B4a #77, B4b #78)
- [x] SSA's rank and window tunable (and the series length, which has no effect, D36); 40 variants in §10.6 on two SYNTHETIC seeds, one with a regime change; `Ai:Provider = Baseline` kept by the result, D44 / ADR-044 (M5; the rank re-run by M1 after ML.NET was found ignoring it)
- [x] A per-dish forecast, its design recorded as a decision, display only (R10), with tests: D45, a share of the day's total by dish weights, in the API (#84) and on the Forecast and Menus pages
- [x] EF Core migrations instead of `EnsureCreated` (D23 updated)
- [x] Sold-out refusals counted per dish and day, in the day report, with tests and Postman requests (D47, R19: the API, the weights and Evaluate #89; shown on Reports and Today)
- [x] The hard-rule Postman demo: separate Newman cookie jars, overlapping last-portion requests, one 201 and one allowed 409, verified at zero stock
- [x] The counter staff's screens: `GetDayOrders` (C1 #92: UC-19, the API with tests and Postman requests) and the `/counter` page (C2: today's orders by window, search, *Mark picked up* and *Mark no-show*, with specs and an end-to-end test of its sign-in and empty states)
- [x] The end-to-end flake found and fixed, or what was tried recorded (F1: the accounts test opened `/register` before the sign-out had answered, so a slow sign-out was cancelled; `signOut` now waits for the sign-in page)
- [x] Published menus deleted (E1) and edited (E2) on the Menus page, with specs and an end-to-end flow; §8.5 no longer lists them as missing (E1 #96: *Published menus* listed and deleted with a second click; E2: each menu edited in its card)
- [x] Sprint-end `code-review` entry in `REVIEW.md`: 0 Critical, 0 Major, 2 Minor (two specs missing in the frontend), fixed with the two skill gaps it named (#98)
- [x] 776 tests, coverage 100 % (1466/1466, 510/510), Newman 222/560 twice, 528 specs, 29/29 end to end

### Sprint 6: Better ordering, menus, forecast and reports

*Planned at the end of Sprint 5 by M1: every slice of the brief is done and in the UI, so this sprint improves the application and adds features. The `v1.0.0` release and the demo stay in the backlog for now.*

**Goal:** first, the application on .NET 11 (D50, the teacher's task, added 30 Nov), with what the move changed reported at the sprint's presentation; then students can change an order instead of cancelling it; then, after the teacher's feedback of 30 Nov, records read as tables, statistics as charts, the app has a moment of delight that fits it and staff can export what they see (D51); the manager copies a menu instead of building each day by hand, sees reports over a period and describes each dish with its allergens (D49); the forecast shows how accurate it has been; the counter's page keeps itself current. Then M1's items of 2 Dec: only students of the faculty sign up (D53), the manager views each chart in the form they prefer, pies included (D54), and the sign-up code really arrives in the student's inbox (D55).

**Scope:**

1. **Students change an order before the cutoff** (`UpdateOrder`, a new slice): the dishes, their quantities and the pickup window of a placed order changed in one request, until the same cutoff as cancelling (R2); stock and window capacity apply to what changes, under the hard rule (R5, a lost race retried once as in `PlaceOrder`); a new rule for it; the API with its tests and Postman requests, then *Change order* in My orders and on the order's page.
2. **A published menu copied to another day** (Menus): *Copy to…* on a published menu's card, and a past day as the source, publish the same dishes, portions and windows on a free date; the copy is then edited as any menu (E2). Through the existing `PublishDailyMenu`.
3. **How accurate the forecast has been** (AI): FA1 adds a Manager-only `/api/v1/menu/forecast/accuracy` query, 10 days by default (5–20), scoring the latest finished working days with orders one day ahead against the served forecaster and seasonal-naive baseline; the Forecast page view is a separate frontend step. Record the measure as D52. No model or setting changes (R10 holds).
4. **Reports over a period** (manager): the day report's totals and per-dish figures summed over a date range, with the no-show rate and the portions turned away sold out (R19), on Reports, with a CSV download of what is shown.
5. **Dish descriptions and allergens** (D49): a description and the EU's 14 allergens per dish, set in Dishes, shown to students on every dish with the D49 note; the domain validates them; the migration is M1's.
6. **The counter's page refreshes itself** while it is open (`/counter`), as *Refresh* does now, never during an action.
7. **Sprint-end `code-review` entry** (runs last, after every other item is merged, including any M1 adds before it; decided by M1 on 1 Dec 2026), then a `fix/` PR for its findings.
8. **The move to .NET 11** (added 30 Nov 2026, set by the teacher, done before items 1–6; D50): the SDK, every project, the `Microsoft.*` packages (EF Core and ASP.NET Core 11) and the local tools on .NET 11, ML.NET from 5.0.1 to 6.0.0, CI on the new SDK; every check gives the same result as on .NET 10 (tests, coverage, Newman, end to end, the Evaluate sweep, a seeded database). What had to change, and why, is recorded in ADR 050 for the sprint's presentation.
9. **Tables, charts, a WOW factor and exports** (added 30 Nov 2026 from the teacher's feedback on the UI, done before items 2–6; D51, amends D43): the UI had too many cards, lists of records would read better as tables, statistics should be charts, and nothing stood out. Cards stay only for a thing a person picks or holds (the student's pans, the ticket); every list of records becomes a table (My orders, Week as days × dishes, Published menus, Dishes, Staff accounts, the Counter's orders per window, Reports and the Forecast's per-dish view, at every width, scrolling sideways on a phone with the first column sticky); every statistic becomes a chart drawn by Apache ECharts as SVG behind one wrapper of ours (Today as a dashboard, Reports, Forecast), always with its numbers in text too. The WOW factor stays in the serving line's character: motion with meaning (pans that fill and empty, numbers that count up, the ticket that prints, a countdown ring), a live Today and Counter, a hero band on the student's menu; every motion off under reduced motion. Staff and the administrator export what a table shows as CSV, built in the browser; the forecast log (§10.8), which no page loads, gets a CSV route for the administrator. Never on the student's pages. Item 6 (the counter's refresh) folds into the live Today and Counter.

10. **Passwords shown on request, a confirm field, and a rail that hides** (added 1 Dec 2026 by M1 after item 9, done before items 2–6; no new decision: it changes D43's fields and staff shell within D51's motion rules, recorded in `DESIGN.md` and §8.5). **Goal:** fewer typing mistakes in passwords, and more room for staff pages. Decided by M1: every password field and the administrator's authenticator code get a show / hide button (the three sign-in pages, Register, and the administrator's *First password* in Staff accounts, which was plain text on purpose and is now hidden until the administrator shows it to read it out); Register gets *Confirm password*, a check of the form's own, since the API never receives it: *Create account* stays enabled, and a mismatch shows under the field on submit with nothing sent, while length and the other checks stay the API's; from 1024 px the staff rail hides to a 56 px strip of the pages' icons (chosen over hiding it completely) and comes back, animated and remembered on the device, and the phone's drawer slides in and out; only the rail for now, other panels decided after M1 sees it. Two PRs: PW1 (the passwords, this plan's line in this section) and RL1 (the rail).

11. **Students sign up with a university email, verified by a code** (added 2 Dec 2026 by M1, after items 1–6 and 8–10; D53, amends D42). **Goal:** only real students of the faculty get an account. A student signs up only with an `@info.uaic.ro` email (R23; the allowed domains are a setting), and the account is added only after the student types the 6-digit code emailed to that address (R24: 15 minutes, a new code after 60 s, 5 wrong attempts). Every existing account keeps working, and staff and the administrator, who have no sign-up, are untouched. Email leaves the API through SMTP from configuration, and in Development through a pickup folder that a development-only route reads back for the end-to-end tests and Newman. Its table is a migration M1 creates. Two PRs: EV1 (the API, with the two new routes beside the old one) and EV2 (the register page's code step, the end-to-end tests and Postman on the new routes, and the old register route retired).

12. **Each chart's form chosen by the viewer, pies included** (added 2 Dec 2026 by M1; D54, amends D51). **Goal:** the manager reads each statistic in the form they prefer. Each chart stays one chart; a *Show as* control in its header switches it among the forms that fit its data, the D51 form first and the default: a pie or a donut for the parts of one whole (today's portions by status, each dish's share), bars stacked, side by side or as 100 %, lines or columns, a window's fill, the forecast's difference. The same numbers are never drawn twice, and the table, the summary in words and the export stay as they are. The choice is remembered in the browser, per chart. Switching forms morphs the marks, off under reduced motion. Three PRs: CH1 (the new forms, a categorical palette, the control and its store), CH2 (Today and Reports), CH3 (Forecast and its accuracy, the end-to-end tests, `DESIGN.md`).

13. **The sign-up code sent to a real inbox** (added 2 Dec 2026 by M1; D55, amends D53; D56, amends D55). **Goal:** a student running the app on our machines receives the code in their university inbox and signs up with it. Decided by M1: live means on our machines (no hosted deployment), and the sender is a dedicated team Gmail account. The SMTP adapter moves to MailKit (timeouts, explicit TLS, a well-formed message with a text and a minimal HTML part, so it stays out of spam); the account and its app password come from user secrets, never the repository; a launch profile, `http-live-mail`, is the one switch to real email, while Development, CI, Newman and the end-to-end tests keep the pickup folder; the register page says to look in the spam folder. **Changed the same day (D56):** EM1's live check found that Gmail drops every SMTP password sign-in from us (any account, both ports, two networks), so the code leaves through **Gmail's HTTP API** with OAuth2 (scope `gmail.send`), from the same team account and with the same message; the refresh token and the OAuth client come from user secrets, after M1 sets up a Google Cloud project once; the MailKit SMTP adapter stays for a relay later. One PR, EM1 (the MailKit work and the Gmail API adapter), merged after M1 receives a code at a real `@info.uaic.ro` address.

Each item ships as one or more PRs. **Order (M1, 1 Dec 2026):** items 8, 1, 9 and 10 are done; then items 2, 5, 4, 3 and 6, then any items M1 adds once those are done (2 Dec: item 11, then 12 and 13), and the review (item 7) last. Every item is done by Thu 3 Dec; none moves to Sprint 7.

**Who:** by §2's areas: the move to .NET 11 M1 (tech lead), every member installing the .NET 11 SDK once it is merged; changing an order M3 (ordering); copying a menu M2 (menus); the forecast's accuracy M5 (AI); reports over a period and the counter's refresh M4 (reporting, fulfilment); dish descriptions and allergens M1 (dishes, the migration); tables, charts and exports M1 with Claude (the frontend, D51), each page's area owner reviewing it; the passwords and the rail (item 10) M1 with Claude; the email verification (item 11) M1 with Claude (accounts, the migration); the chart forms (item 12) M1 with Claude, M4 (reporting) reviewing; the real email (item 13) M1 with Claude, M1 creating the team Gmail account; the review M2. As in Sprint 5, M1 may build an item with Claude and its owner reviews it; the wrap-up records who did what. **As done:** M5 built the API halves of items 4 and 3 (RP1 #115, `GetPeriodReport`, planned for M4; FA1 #116, `GetForecastAccuracy` with D52); M1 rebased both onto `main`, fixed what CI would have caught and the clashes with work merged meanwhile, and merged them after checking them as CI does, with no separate review (D25). M1 built everything else with Claude: items 8, 1, 9, 10, 2 and 5, the UI halves of 4 and 3 (RP2, FA2), 6, 11, 12 and 13, and the review (item 7, planned for M2: three findings, all fixed in #134). M1 merged every PR of the sprint (#100–#134, D25). §2's ownership table is unchanged.

**Other README sections it changes, each in the item's PR:** §5 (the new rules of items 1 and 5), §6 and §7 (`UpdateOrder`, the accuracy and the period report's routes and error codes), §8.2 and §8.5 (new code, what each page does), §10 (item 3's measure), §11 (test counts), §15 (item 3's decision, D52; D49 is in this plan's PR, with §3; D50 in item 8's PR, which also changes §8.2, §14, §16 and §17; D51 in item 9's first PR, with `DESIGN.md`; item 9's later PRs change §7 and §10.8 (the forecast log's route), §8.5 (the pages, the design and every export) and §11); item 11: §3 and §15 (D53) in its decision's PR, then §5 (R15, R16, R23, R24), §6, §7 (routes, errors, route 20 retired), §8.2, §8.5 (Register), §11 and §17 (where a code goes in Development) in EV1 and EV2; items 12 and 13: §12 and §15 (D54, D55; D56 in its own decision's PR) in their decisions' PR, then item 12 §8.5 (each chart's forms) and §11, item 13 §8.2, §11 and §17 (real email on a machine).

**Deliverables**

- [x] `UpdateOrder`: the API with its rule, tests and Postman requests (#101); *Change order* in the UI, with specs and an end-to-end flow
- [x] A published menu copied to another day on Menus, with specs and an end-to-end flow (CP1: *Copy to…* on every menu and *Copy from a past day*)
- [x] FA1: the one-day-ahead forecast-accuracy API and shared backtest, D52, with handler/integration tests, route authorization and Postman coverage
- [x] FA2: the forecast's accuracy on the Forecast page (tiles, a sentence, a line chart and a table with *Export CSV*; the baseline said to be the forecast while it answers)
- [x] Reports over a period: the API with tests and Postman requests (RP1: `GetPeriodReport`), Reports with a period view and a CSV download (RP2: *Day* and *Period*, both period tables exported), with specs and an end-to-end flow
- [x] Dish descriptions and allergens (D49): domain, migration, API, tests, Postman (AL1: R21, R22); Dishes edits them, students see them with the note (AL2: a description field and the 14 as toggle chips in both of Dishes' forms; on each pan the description and the allergens in words, the note once per menu page), with specs and end-to-end flows
- [x] The counter's page refreshes itself, with specs (CR1: every 30 s while seen, never during an action, a read or a search typed; *Updated* from the API's clock)
- [x] The application on .NET 11 and ML.NET 6.0.0 (D50), every check as on .NET 10, CI on the new SDK; what changed in ADR 050
- [x] Tables, charts and the WOW factor (D51): the decision and `DESIGN.md`'s rules; the chart, table and motion foundations; Today as a dashboard; Reports and Forecast; the card lists as tables; the WOW pass; each with specs, end-to-end flows and shots
- [x] Passwords shown on request on every password field and the administrator's code, *Confirm password* on Register (item 10, PW1), with specs and end-to-end checks
- [x] The staff rail hides to an icon strip and comes back, remembered; the phone's drawer slides (item 10, RL1), with specs, an end-to-end flow and shots
- [x] CSV exports for staff and the administrator (D51): from each staff table in the browser, and the forecast log as a CSV route for the administrator with tests and Postman requests (#110), downloaded from the administrator's page, every export checked (EX2)
- [x] Student sign-up with an `@info.uaic.ro` email and a verified code (item 11, D53): the API with R23, R24, the email sender, tests and Postman requests (EV1); the register page's code step, the end-to-end tests on the new routes, the old register route retired (EV2) (EV1 #125, EV2 #126)
- [x] Each chart's form chosen by the viewer, pies included (item 12, D54): the new forms, the palette and the control (CH1); Today and Reports (CH2); Forecast, its accuracy, the end-to-end tests and `DESIGN.md` (CH3); with specs and shots
- [x] The sign-up code sent to a real inbox (item 13, D55, D56): the message, the Gmail API adapter (and MailKit for SMTP), the settings and user secrets, the `http-live-mail` profile, the spam hint, tests (EM1), and a code received at a real university address (M1, 2 Dec: in the inbox, not spam, and the account signed in)
- [x] Sprint-end `code-review` entry in `REVIEW.md` and the `fix/` PR for its findings (item 7, last): 1 Critical (a change crossing the cutoff could save the menu without the order), 1 Major and 1 Minor, each fixed with a test that fails without it (#134)

### Sprint 7: Three languages, passwords, an undo at the counter, and a screen reader's view

*Planned at the end of Sprint 6 by M1 with Claude (2 Dec 2026): the multi-language item is M1's own; the other four are Claude's suggestions, all taken by M1. The `v1.0.0` release and the demo stay in the backlog. Items 7 and 8 were added by M1 on 5 Dec 2026, after item 1's first step; items 9 to 13 by M1 on 7 Dec 2026, from Claude's suggestions, while the team finishes items 4 and 5.*

**Goal:** the application speaks Romanian, English and French; a student's cart is kept on every device, and no single order takes more than a share of a dish; a student who forgets their password gets back in by an emailed code and everyone can change their own; counter staff put right a mark set by mistake; a student hides the dishes with the allergens they avoid; and every page works by keyboard and screen reader to WCAG 2.2 AA. Added on 7 Dec: no password can be guessed without end, a student gets an email for each order placed, the counter reads the ticket's QR code, and students rate the dishes they picked up.

**Scope:**

1. **The UI in Romanian, English and French** (M1's item; D57). Every word the UI says (pages, buttons, labels, messages, each error code's message, the allergen names, the exports' column headers, the page titles), with dates, times, numbers and RON amounts in each language's format; what people typed and the API's own `detail` texts stay as they are. Angular's own i18n with the translations loaded at start into one build; the language is the one chosen, else the browser's if it is one of the three, else English; switching reloads the app, and the cart (and a change of order in progress) is kept in `sessionStorage` across the reload (from item 7 the cart is kept in the database, D60). The sign-up email in the page's language. CI fails on a text with no Romanian or French translation. The French is checked by a reader of French before `v1.0.0`.
2. **Forgot and change password** (D58, amends D53 and D42). A student resets a forgotten password with a 6-digit code emailed to them, by R24's rules (15 minutes, a new code after 60 s, 5 wrong codes), and the API never says whether an email has an account (R25); every role changes its own password, giving the current one first (R26); the administrator resets a staff password; a changed password ends every other session of the account (a security stamp checked on every request, as R18's check does). The reset email in the page's language. A `SecurityStamp` column and a `PendingPasswordResets` table: the migration is M1's.
3. **Counter staff undo a mark** (D59). *Picked up* or *No-show* goes back to *Placed* on the order's own day, at any time that day (R27), by counter staff; nothing else moves (stock and the booking were never moved by a mark). An *Undo* on the counter's row.
4. **Students hide dishes by allergen** (no new decision: D49's meaning holds). On the student's menu, a filter of the 14 allergens hides the dishes that list any chosen one, remembered in this browser; a dish with no allergens listed stays shown, marked as *No allergens listed*, never as safe (D49's note). In the UI only: the menu already carries each dish's allergens.
5. **An accessibility pass** (WCAG 2.2 AA, in the three languages): an automated check of every page in the end-to-end tests, then by hand keyboard use, visible focus, names and roles for a screen reader, announced changes (the cart, the counter's refresh, errors), contrast, target size and reduced motion; every finding fixed, and what was checked recorded in `DESIGN.md` and §11.
6. **Sprint-end `code-review` entry** (last, after every other item is merged), then a `fix/` PR for its findings.
7. **The cart in the database** (M1's item, 5 Dec 2026; D60, amends D57). One cart per student and menu day, for a new order, saved as the student changes it and found again after signing out or on another device; it never holds portions or a window's place (stock is checked only when the order is placed, R4). Saving checks the day's menu is open, each dish is on it and the window is one of its slots (R28). Two routes, 35 `GetCart` and 36 `SaveCart`; placing the order deletes the day's cart in the same save. A change of a placed order in progress stays in the tab's `sessionStorage`. A `Carts` table: the migration is M1's.
8. **An order takes at most a share of each dish** (M1's item, 5 Dec 2026; D61). At most `max(1, floor(20 % × portions cooked))` of each dish per order (R29), the share in the canteen's settings; `PlaceOrder`, `UpdateOrder` and `SaveCart` check it (`Order.TooManyPortions`, 422), and the menu's answer gives each dish's `maxPerOrder` so the cart stops there. No migration.
9. **Two improvements** (M1's, 7 Dec 2026; no new decision). The Staff table's actions wrap from 1024 px when a row has no room for all three (in Romanian *Reset password* was reached only by scrolling sideways at 1440 px, #149); on a phone the table still scrolls sideways (UI4). The route specs that open each area get 20 s, since the first visit to the manager's area passed vitest's 5 s in a full local run.
10. **A limit on wrong sign-ins** (M1's, 7 Dec 2026; D62, amends D42). Five wrong sign-ins for one email within 15 minutes lock that email's sign-in until the oldest of them is 15 minutes old, the right password refused too; a wrong password, an unknown email and a wrong administrator code all count, and a success clears the count (R30). Fifty wrong sign-ins from one client address lock that address the same way. Route 21 answers 429 `Account.TooManySignIns` with `Retry-After`; the sign-in pages say when to try again, and the student's links to a new password: a student's reset lifts the lock (M1, 8 Dec, at S1). Kept in memory (a restart clears it), the numbers in the canteen's settings; no migration.
11. **An email confirming a placed order** (M1's, 7 Dec 2026; D63, amends D53 and D58: notifications were out of scope). After `PlaceOrder` saves an order, the student gets one email with the day, the window, the dishes and the total, in the page's language (an optional `language` on route 12, as route 32). Not on a change or a cancel; a failed send never fails the order.
12. **A QR code on the ticket, scanned at the counter** (M1's, 7 Dec 2026; D64). The student's ticket shows a QR code holding the order's id; the counter's *Scan* opens the camera, reads it (`jsQR`; Chrome on Windows has no `BarcodeDetector`) and shows and highlights the order's row with the focus on its *Picked up*, which staff still press. An order that is not on today's list says so. Typing a name stays. No API change.
13. **Students rate the dishes they picked up** (M1's, 7 Dec 2026; D65). Thumbs up or down per dish of the student's own picked-up order, until 7 days after its day, changeable in that time (R31); route 42 `RateOrderDishes` (`PUT /orders/{id}/ratings`), the student's orders (route 16) give each line its rating. The period report (route 30) and its CSV give each dish its thumbs up and ratings. A `DishRatings` table, unique per order and dish (M1's migration).

Each item ships as one or more PRs. **Order (M1, 2 Dec 2026, items 7 and 8 placed on 5 Dec):** languages first, then items 7 and 8, then items 2, 3 and 4, the accessibility pass after them (so it checks every new page in every language), and the review (item 6) last. **Items 9 to 13** (7 Dec): in that order, before the review. Every item was done by Thu 10 Dec (the review's fixes merged that day, #162); none moves to Sprint 8.

**Who:** by §2's areas: the languages M1 with Claude (the frontend); passwords M1 (accounts, the migration); the undo M5 (fulfilment, the order's state machine; §2 gives the area to M4); the allergen filter M2 (the student's menu); the accessibility pass M4 with Claude (handed to the team on 6 Dec 2026; M1 with Claude before); the cart in the database and the share of a dish M1 with Claude (orders and the student's menu; the migration M1's); the review with the `code-review` skill (M1's since 6 Dec 2026, M5's before). Items 9 to 13 M1 with Claude (item 13's migration M1's). #115 and #116 of Sprint 6 were built by M5 and merged by M1 without a separate review (D25), as Sprint 6's *As done* says.

**Other README sections it changes, each in the item's PR:** §3 (the languages and the reset email, in this plan's PR), §4 (the undo's two arrows), §5 (R25–R29), §6 and §7 (the cart's routes 35 and 36, then the password and undo routes, numbered from 37; their error codes, `Order.TooManyPortions` among them; `maxPerOrder` on route 9), §8.2 and §8.5 (new code, the language switch, the cart kept in the database, what each page does), §11 (test counts, the translation and accessibility checks), §15 (D57–D59 in this plan's PR, D60 and D61 in their docs PR), §17 (choosing a language when running the app). Items 10 to 13: §3 (the confirmation email; the QR code and ratings in the UI's list), §4 (the rating), §5 (R30, R31), §6, §7 (route 42, `Account.TooManySignIns`, route 12's `language`, routes 16 and 30's new fields), §8.2, §8.5, §11, §17 (the sign-in settings), D62–D65 in this plan's PR.

**Deliverables**

- [x] The UI in Romanian, English and French (D57): every text marked and translated, the locale formats, the switch on the sign-in pages, *Me* and the staff rail, the cart kept across the reload, the sign-up email in the page's language, the CI check for missing translations, with specs and an end-to-end flow
- [x] The cart in the database (D60): the `Cart` aggregate and `Carts` table, routes 35 and 36 with R28, `PlaceOrder` deleting the day's cart, tests and Postman requests; `CartStore` over the API, with specs and an end-to-end flow (a cart found again after signing out and back in)
- [x] An order takes at most a share of each dish (D61): R29 in `PlaceOrder`, `UpdateOrder` and `SaveCart`, `maxPerOrder` on every menu answer (routes 6 to 10, so the student's range read has it too), tests and Postman requests; the cart's *+* stopping at the limit, with specs
- [x] Forgot and change password (D58): the API with R25, R26, the administrator's reset, the security stamp, tests and Postman requests; *Forgot your password?*, *Change password* for every role and *Reset password* on Staff, with specs and end-to-end flows; a reset code received at a real university address (checked live by M1 on 7 Dec, with real email)
- [x] Counter staff undo a mark (D59): the API with R27, tests and Postman requests; *Undo* on the counter, covered by specs (as pickup and no-show, because the e2e API closes today at 00:00)
- [x] Students hide dishes by allergen: the filter on the student's menu, remembered, with specs and an end-to-end flow
- [x] The accessibility pass (WCAG 2.2 AA): the automated check on every page in the end-to-end tests, the manual checks, every finding fixed, recorded in `DESIGN.md` and §11 (M4 with Claude, 9 Dec 2026)
- [x] Two improvements (item 9): the Staff table's actions wrap from 1024 px, checked in Romanian and English at 1440 px and 360 px; the route specs' timeout
- [x] A limit on wrong sign-ins (D62): R30 on route 21 with `Retry-After`, a student's reset lifting it, the settings, tests and Postman requests (never failing a seeded account 5 times); the sign-in pages' message in the three languages, with specs and an end-to-end flow (item 10, S1)
- [x] An email confirming a placed order (D63): `PlaceOrder` sends it after the save in the page's language, a failed send never failing the order, tests; checked once with real email
- [x] A QR code on the ticket, scanned at the counter (D64): the code on the ticket, *Scan* with the camera selecting the order's row, with specs and an end-to-end check
- [x] Students rate the dishes they picked up (D65): R31, route 42, ratings on route 16 and in the period report and its CSV, tests and Postman requests; M1's migration (RT1, #159); the buttons on the order page and the report's *Liked* column, with specs, and the publisher's end-to-end flow reading the unrated dash and the CSV's two columns (RT2). No end-to-end test rates a dish: the e2e API's 00:00 cutoff means no order can be picked up there (as the counter's handing out, C2), so the integration tests and the order page's specs cover rating
- [x] Sprint-end `code-review` entry in `REVIEW.md` and the `fix/` PR for its findings (item 6, last): 0 Critical, 2 Major, 2 Minor (#161), all fixed (#162)

### Sprint 8: Payments, a profile and the student's own data

*Planned at the end of Sprint 7 by M1 with Claude (10 Dec 2026): the brief's backlog is empty but for the `v1.0.0` release and the demo, which stay on hold. M1 asked for big features: payments and the profile are Claude's suggestions, taken by M1 with every choice as Claude recommended. Notifications, the third suggestion, come in if time allows, else in Sprint 9 (which overlaps the winter break). The smaller items are the ones Claude first suggested. Item 9 was added by M1 on 11 Dec 2026, after the teacher's review of `main` at `d78c26d` (9.0/10): every finding is fixed this sprint, by the teammates; the presenting guide (item 6) and the presentation became M1's.*

**Goal:** an order has a real price and is paid, from a prepaid wallet or at the counter, and the money can be added in cash at the counter or by card; every account has a profile, and a student can see, download and delete what the canteen stores about them; the ratings of Sprint 7 show up where the manager plans, with data in every seeded database.

**Scope:**

1. **Payments** (D66, D67; amends §3). Each order is paid `Wallet` (charged when placed) or `AtCounter` (cash on pickup); route 12 gains `payment`, `AtCounter` when missing. A `Wallet` per student as an append-only ledger whose balance never goes below zero, with a `Version` so two orders cannot spend the same money (a second hard-rule load test). Each order line keeps its price at ordering time. `UpdateOrder` charges or refunds the difference, a cancel before the cutoff refunds, a no-show keeps the charge, an undo moves no money. Counter staff top up in cash (1 to 500 RON, audited); a student tops up by card through Stripe Checkout in test mode, credited only by Stripe's signed webhook, once per session; the API refuses a live key and uses a fake provider without keys. The student's *Wallet* page and the ticket's choice; the counter's *Top up*; the takings in the day and period reports and their CSVs. M1's migration.
2. **A profile and the student's own data** (D68; amends D57, D42 and R18). A profile for every role: the display name, the preferred language stored and used by every email; a student's hidden allergens kept on the account. *Download my data* (one JSON file, never the password hash). *Delete my account* with the current password, refused while an order is to collect or the wallet holds money, then the account removed and its records anonymised. The administrator deactivates and reactivates students. M1's migration.
3. **SYNTHETIC ratings in the seed.** `tools/CampusCanteen.Seed` gives picked-up orders thumbs up or down, a different liked share per dish, so the period report's *Liked* has data in every seeded database.
4. **Ratings where the manager plans.** The last 30 days' liked share beside each dish on *Dishes* and beside each dish's forecast on *Forecast*, read from the existing ratings; the forecast itself is unchanged (R10).
5. **An end-to-end test that rates a dish.** A Playwright project against an API whose cutoff is 23:59: an order placed, picked up, rated, then the period report's *Liked*; and the counter's scan finding today's order. It closes the gap ADR 065 records.
6. **The presenting guide for Sprint 7** (`docs/demo-guide.md`): the 15-minute order of the Sprint 7 presentation (student, counter, rating, report), what works before the 10:00 cutoff, and the Gmail token checked the day before (README §17).
7. **Notifications** (if time allows, with its own decision then; else Sprint 9): an outbox sent by a background service, an in-app centre, email by the student's choice, a reminder before the cutoff, a waitlist for a sold-out dish.
8. **Sprint-end `code-review` entry** (last, after every other item is merged), then a `fix/` PR for its findings.
9. **The teacher's review of 10 Dec** (D69; M1's item, 11 Dec 2026). The review of `main` at `d78c26d` (9.0/10, grade A: 0 Critical, 3 Major, 8 Minor) is recorded in `REVIEW.md`, and every finding is fixed, one PR each: **F1** HTTPS outside Development (MAJ-01); **F2** ESLint on the frontend in CI and every subscription torn down (MAJ-02, MIN-04); **F3** dependency scanning in CI and the coverage summaries on every run (MAJ-02); **F4** the report readers' own tests, then their long queries as named projections (MIN-01, MIN-06); **F5** parameter records for the 6–8-parameter signatures, `CancelOrderHandler` split, `Async` names and one type per file, with a test that the model matches the migrations (MIN-05); **F6** the chart builders and the student menu's `load` split (MIN-02, MIN-03); **F7** dedicated tests for the email adapters and the repositories (MIN-01); **F8** the development credentials out of the repository (MIN-08); **F9** the README and `PROMPTS.md` split into `docs/` chapters, keeping section numbers and IDs (MIN-07), last. MAJ-03 (almost all the work by one member) is answered by who does the items: each teammate authors their own. No migration and no new route.

Each item ships as one or more PRs. **Order (M1, 10 Dec 2026):** payments first (the domain and the API with M1's migration, then the counter's top-up and the UI, then the reports, then Stripe), then the profile (the API with M1's migration, then the UI), then items 3 to 6, which a teammate may take at any time; item 9's F1–F8 at any time too, F9 last of them on a day with no other PR open; notifications only once items 1 to 6 and 9 are merged, and the review last.

**Who:** M1 with Claude: payments and the profile (both migrations M1's), notifications if they come. Items 3 to 5 are open for teammates to pick (by §2's areas: the seed M5, the manager's pages M2, the end-to-end test M4); M1 with Claude takes any left. Item 9's fixes are the teammates' to pick, each authored by whoever takes it (suggested: F1, F5, F9 M3; F2, F6 M2; F3, F7 M5; F4, F8 M4). The presenting guide (item 6), the review with the `code-review` skill and the presentation, M1.

**Other README sections it changes, each in the item's PR:** §3 (payments and the profile, in this plan's PR), §4 (the `Wallet` aggregate, the order's payment and line prices), §5 (the new rules, from R32), §6 and §7 (the new use cases and routes, from route 43, and their error codes), §8.2 and §8.5 (new code and pages), §10 (the forecast page's ratings, as a display only), §11 (test counts, the second hard-rule load test, the new end-to-end project), §14 (risk 7), §15 (D66 to D68, in this plan's PR; D69 in item 9's plan PR), §17 (Stripe's test keys and CLI). Item 9: §7 (HTTPS outside Development), §8.5 (lint), §11 and §13 (lint, audits, coverage summaries, new tests), §17 (the generated credentials, `npm run lint`), then F9 moves every section into `docs/`.

**Deliverables**

- [x] Payments (D66): the `Wallet` aggregate and ledger, line prices, the order's payment; `PlaceOrder`, `UpdateOrder`, `CancelOrder` charging and refunding (W1); the student's wallet, the counter's top-up and payout, routes 43 to 45 (W2); tests, the wallet's hard-rule load test and Postman requests; M1's migration
- [x] Payments in the UI (W3): *Wallet*, the ticket's choice, the order's payment on its page and at the counter (routes 16 and 27 give `payment` and `total`), the counter's *Top up* and *Pay out*, with specs and an end-to-end flow
- [x] The takings in the day and period reports (routes 17 and 30, W2) and on Today, with their CSVs (W3), with tests and specs
- [x] Card top-up through Stripe's test mode (D67, W4): routes 46 and 47, the signed webhook, the fake provider and its page (route 48), the live-key refusal, *Top up by card* on the *Wallet* page, tests; README §17
- [x] The card top-up checked once by M1 with a test card and the Stripe CLI (§17)
- [x] The profile's API (D68, P1): routes 49 to 54 (the profile, the export, the deletion, the administrator's students), R36 and R37, R18 widened, emails in the stored language, M1's migration `AddProfile`, tests and Postman requests
- [x] The profile's pages (D68, P2): *Me* and the staff profile, the language and allergens saved, *Download my data*, *Delete my account*, the administrator's *Students*, with specs and end-to-end flows
- [x] SYNTHETIC ratings in the seed (item 3)
- [x] Ratings beside *Dishes* and *Forecast* (item 4), with specs
- [x] An end-to-end test that rates a dish (item 5): the late run, `npm run e2e:late` (an API with a 23:59 cutoff), orders, scans, picks up and rates today's order and reads *Liked* and the CSV; in CI after the main run
- [ ] The presenting guide for Sprint 7 (item 6)
- [ ] Notifications (item 7), if time allows, else moved to Sprint 9
- [x] The teacher's review (item 9, D69): `REVIEW.md` entry and ADR 069 (this plan's PR)
- [x] F1 HTTPS outside Development (MAJ-01): the redirect, HSTS, an always-`Secure` cookie and forwarded headers only from configured proxies, outside Development; 6 integration tests
- [x] F2 ESLint on the frontend in CI, subscriptions torn down (MAJ-02, MIN-04): `npm run lint` clean and in CI, every component subscription ending with its component, the review's naming findings fixed
- [x] F3 Dependency scanning in CI, the coverage summaries on every run (MAJ-02)
- [x] F4 The report readers' tests and named projections (MIN-01, MIN-06)
- [x] F5 Parameter records, `CancelOrderHandler` split, naming, the model-drift test (MIN-05)
- [x] F6 The chart builders and the student menu's `load` split (MIN-02, MIN-03): five files by chart kind behind `chart-options.ts`, `chooseMenuDate`
- [x] F7 Tests for the email adapters and the repositories (MIN-01)
- [x] F8 The development credentials out of the repository (MIN-08): generated per machine (`--dev-accounts`) and per CI run, read by the API, the e2e tests and Newman; existing accounts follow the file
- [ ] F9 The README and `PROMPTS.md` split into `docs/` (MIN-07), last
- [ ] Sprint-end `code-review` entry in `REVIEW.md` and the `fix/` PR for its findings (item 8, last)

### Brief backlog not yet assigned to a sprint

The `v1.0.0` release and the rehearsed final demo (§18). We schedule them ourselves, a few per sprint, so that everything is done before the February presentation.

---

## 13. How we work

### Workflow

```mermaid
flowchart LR
    I["Issue<br/>Ready"] --> B["Branch<br/>feat/place-order"]
    B --> C["Commits<br/>conventional"]
    C --> PR["Pull request<br/>template + rule IDs"]
    PR --> CI{"CI green?"}
    CI -- no --> C
    CI -- yes --> RV{"1 approval from reviewer<br/>(M1 may merge own PRs, D25)"}
    RV -- changes --> C
    RV -- approved --> M["Squash merge<br/>to main"]
    M --> D["Issue Done"]
```

- **Board:** [CampusCanteen project](https://github.com/users/IntCommandNew/projects/1) with columns *Backlog → Ready → In progress → In review → Done* (move your own cards; closed issues and merged PRs go to *Done* automatically); one milestone per sprint; labels `slice`, `crud`, `domain`, `ai`, `infra`, `test`, `skill`, `bug`, `docs`, `buffer`, `later`, `rule:R1`…`rule:R14`.
- **Branches:** short-lived, from `main`: `feat/<slice>`, `fix/<issue>`, `test/<topic>`, `skill/<name>`, `docs/<topic>`. Rebase on `main` before asking for review.
- **Commits:** Conventional Commits (`feat(place-order): reserve portions with concurrency check`).
- **`main` is protected:** PR only, 1 approval, stale approvals dismissed on new commits, conversations resolved, linear history, no force-push, no deletion. Squash merge is the only merge method, the squash commit uses the PR title and description, and merged branches are deleted automatically. **CI is a required check:** a PR can be merged only when both CI jobs, `Build, test, Newman` and `Frontend build, specs, end to end` (§13, CI pipeline), have passed on it; the branch does not have to be up to date with `main` first. The rules do not apply to repository admins, so M1 (the only admin) may merge their own PR without an approval (D25); every other PR still needs one.
- **PR size:** aim for < 400 changed lines; a slice can be split into domain → handler → endpoint PRs.

### Repository configuration

| File | Purpose |
| --- | --- |
| `global.json` | Pins the .NET 11 SDK band (any `11.0.x` from `11.0.100`, newest feature band installed) so every laptop and CI build alike (D50) |
| `CodeMetricsConfig.txt` | `CA1502: 10`: with CA1502 switched on in `.editorconfig`, any method above a cyclomatic complexity of 10 fails the build (D22) |
| `Directory.Build.props` | Shared for every project: `net11.0`, nullable, implicit usings, warnings as errors, recommended analyzers, `CodeMetricsConfig.txt` as an analyzer file, and `EnforceCodeStyleInBuild` so the `.editorconfig` style rules fail the build too |
| `Directory.Packages.props` | Central Package Management: every NuGet version lives here once; FluentAssertions is pinned to `7.*`; transitive pinning, so a version here also applies where a package arrives through another one: ML.NET's and EF Core tooling's dependencies are pinned to the 11.0 line (D50) |
| `.editorconfig` | One code style for everyone (file-scoped namespaces, `var`, UTF-8, final newline); its `warning` rules are build errors |
| `.gitattributes` / `.gitignore` | Line-ending normalisation (LF in the repository, LF always for `*.sh`); ignores build output, local `*.db`, raw coverage and personal Claude files |
| `src/CampusCanteen.Api/appsettings.json` | `ConnectionStrings:Canteen` (`Data Source=canteen.db`), the `Canteen` options (time zone, order cutoff, …) and the fixed URL `http://localhost:5080` |
| `CLAUDE.md` | Process rules for Claude Code: sources of truth, README sync, the Sprint 2 skills-only rule, project rules |
| `.claude/settings.json` | Shared Claude Code permissions (build/test/git read-only allowed; force-push and every `dotnet ef` / `dotnet-ef` command denied) and the clock-guard hook |
| `.claude/hooks/forbid-system-clock.sh` | Rejects `DateTime.Now`/`UtcNow`/`Today` and `DateTimeOffset.Now`/`UtcNow` in `src/**/*.cs` the moment Claude writes them. Needs `bash` on `PATH` (Git for Windows provides it); without it the hook does not run and only CI catches a violation |
| `.github/pull_request_template.md`, `.github/ISSUE_TEMPLATE/` | PRs carry the Definition of Done; issues follow the Definition of Ready (slice, task, bug) |
| `.github/workflows/ci.yml` | The CI pipeline below, two jobs: the API (vulnerable packages, build, code style, no system clock, every test with the 100 % coverage gate, Newman twice) and the frontend (vulnerable packages, build, specs, end-to-end tests), each with its coverage summary on the run's page; short artifact lifetimes (D34); runs on every PR to `main` and on `main` |
| `.github/dependabot.yml` | Dependabot (D69, F3): every Monday, update PRs for NuGet (`Directory.Packages.props`), npm (`frontend/`) and the GitHub Actions; minor and patch updates grouped, one PR per ecosystem (the Angular packages in one group), a major one alone; at most 5 open per ecosystem; a release at least 14 days old (`cooldown`); labelled `dependencies` by Dependabot. Never proposed: `@playwright/test` (it moves with the CI image tag, D39: bumped by hand), a major Angular version (`ng update`, one at a time), FluentAssertions 8 (Sprint 2), or a major version of `xunit.runner.visualstudio`, Tailwind, TypeScript, `@types/node` or jsdom (each an upgrade of its own, taken by choice; M1, 13 Dec 2026, after the first scan proposed all five). M1 merges them like any PR |
| `.claude/skills/<name>/SKILL.md` | Our nine skills: `cqrs`, `efcore-sqlite-repositories`, `unit-testing`, `integration-testing`, `postman-newman`, `angular-frontend`, `frontend-testing`, `ml-forecasting`, `code-review` (writes only `REVIEW.md`). Each has a YAML header, a *Context* section (the paths, types and README sections Claude needs, so it does not explore), rules, layout and an output example. Plus three third-party skills of design guidance for building, reshaping and critiquing the UI, each kept **unchanged** as a vendor copy with its licence (so they have no *Context* section; `angular-frontend` still sets our UI's rules): `frontend-design` (Anthropic's, from `anthropics/skills` at `41bbe19d1a1a`, Apache 2.0); `impeccable` (from `pbakaus/impeccable` at `b49177d32788`, Apache 2.0 with its `NOTICE.md`; its `scripts/` are left out, so its engine, which downloads a native binary and can install an edit hook, never runs and the skill reads `PRODUCT.md`/`DESIGN.md` directly); `ux-designer` (from `szilu/ux-designer-skill` at `342ccb82d01f`, MIT). Update one by copying a newer upstream version, never by editing it (`PROMPTS.md` entries 32 and 36) |
| `PROMPTS.md` | Log of every skill change and of runs that taught us something: what was asked, which skill ran, the result, and each skill change with its before/after, so later runs avoid earlier mistakes (D26). Sprint 2 logged every run |
| `REVIEW.md` | The `code-review` skill's review of `main` at every sprint end: the findings table and how each finding was resolved (D26) |
| `tests/.editorconfig` | Test-only analyzer exceptions, each with its reason (CA1707 off: the `Given_When_Then` names need underscores) |
| `tests/coverage.runsettings` | Coverage scope: the domain and the handlers (§11) |
| `tests/Shared/TestClock.cs` | The one `TestClock`, linked into clock-using test projects with `<Compile Include="..\Shared\TestClock.cs" Link="TestClock.cs" />` |
| `.config/dotnet-tools.json` | Local tools: ReportGenerator 5.6.1 and `dotnet-ef` 11.0.0 (`dotnet tool restore`); both run only on the .NET versions they ship for (`rollForward: false`), so they move with the SDK (D50) |
| `frontend/package.json`, `frontend/package-lock.json` | The frontend's scripts (`npm start`: dev server with the `/api` proxy; `npm run build`: production build; `npm test`, `npm run e2e`) and its dependencies (Angular 22, D32), pinned by the lock file (`npm ci`) |
| `frontend/tsconfig*.json` | TypeScript strict, and Angular's `strictTemplates`: every template binding is type-checked at build time |
| `frontend/eslint.config.mjs` | ESLint (D69): angular-eslint's recommended rules for TypeScript and templates with its accessibility rules, and typescript-eslint's; `npm run lint` passes with no error and no warning, and CI runs it |
| `src/CampusCanteen.Api/Properties/launchSettings.json` | Run profiles: `http` (the default: what `dotnet run` and CI use, the real 10:00 cutoff) and `http-late-cutoff` (cutoff 23:59, to order for today while testing, §17) |
| `frontend/angular.json` (`test` target), `frontend/tsconfig.spec.json` | The spec runner: Angular's `unit-test` builder with Vitest on jsdom (no browser), coverage into `frontend/coverage/` (gitignored) |
| `frontend/playwright.config.ts` | The end-to-end runner: one worker, the API on a fresh temporary database with a `00:00` cutoff and the dev server started when not running; the database is deleted after the run (`e2e/global-teardown.ts`); `E2E_CHANNEL=chrome`/`msedge` uses an installed browser instead of Playwright's Chromium |
| `frontend/proxy.conf.json` | Development proxy: `/api` → `http://localhost:5080`, so the browser talks to one origin and the API needs no CORS |

Personal overrides go in `CLAUDE.local.md` and `.claude/settings.local.json` (both gitignored). Claude's memory is per machine: anything the whole team must know goes in `CLAUDE.md` or this README.

### Code generated from Claude skills

- **Sprint 2 (required by the teacher):** production and test code is generated by Claude from the skills in `.claude/skills/`; generated code is not edited by hand. A wrong result means a change to the `SKILL.md`, a re-run, and a `PROMPTS.md` entry.
- **From Sprint 3 (our choice, D26):** skills for the important, repeated work (slices, persistence, tests, reviews); small or one-off tasks are done directly, and code may be edited by hand. When a skill gives wrong output, the skill is fixed too, so the next run does not repeat the mistake, and `PROMPTS.md` says what changed and why. When a skill no longer matches the code, it is updated in the same PR, its *Context* section included.
- **Sprint end:** the `code-review` skill reviews `main` and appends that sprint's entry to `REVIEW.md`. Each finding is then fixed, with its PR number in the entry's *Resolution* table, or kept with a reason.
- A change to a skill is a PR like any other (label `skill`).

### Definition of Ready (an issue can be started when…)

- the slice name, route and rule IDs are written down;
- acceptance criteria are written as Given / When / Then;
- it has an owner, a reviewer and a sprint milestone.

### Definition of Done (a slice is done when…)

- [ ] endpoint, command/query, handler and validator exist in its `Features/` folder;
- [ ] expected errors return `Result` failures, **no exceptions for business rules**;
- [ ] every clock-dependent decision uses `TimeProvider`;
- [ ] domain and handler unit tests (`Given_When_Then`, `[Trait("Rule", …)]`) cover every rule the slice touches, and coverage stays at 100 % for domain and handlers;
- [ ] an integration test covers at least one happy path and one failure, asserting status, body and database state;
- [ ] Postman has at least 3 requests for the slice (happy path, 404/400, one edge case) plus one for every error code of the slice, each checking its status and code, and Newman passes twice on one database (`postman-newman` skill);
- [ ] if a skill gave wrong output, the skill is fixed too and `PROMPTS.md` says what changed (D26); a finding from `REVIEW.md` that this PR fixes has its *Resolution* row filled;
- [ ] CI is green (build, tests, coverage, forbidden-API check, Newman);
- [ ] reviewed and approved by the assigned reviewer;
- [ ] README / ADR updated if behaviour or a rule changed.

### CI pipeline (`.github/workflows/ci.yml`)

Runs on every pull request to `main` and on every push to `main` (and by hand, *Run workflow*), on `ubuntu-latest`; a newer push to the same branch cancels the run still going. Two jobs run in parallel; in each, the first failing step fails the job.

**Build, test, Newman** (the API):

1. `actions/checkout@v7`, `actions/setup-dotnet@v6` with the SDK from `global.json` (all actions on Node 24); `dotnet restore` and `dotnet tool restore` (ReportGenerator); then `dotnet list package --vulnerable --include-transitive`, printed in the log, and the job fails if a package has a known **high** or **critical** vulnerability (D69, F3)
2. `dotnet build` (warnings are errors, so code style and complexity above 10 fail it too)
3. `dotnet format --verify-no-changes`
4. **Forbidden-API check:** fails if `DateTime.Now`, `DateTime.UtcNow`, `DateTime.Today`, `DateTimeOffset.Now` or `DateTimeOffset.UtcNow` appears under `src/` (the pattern of `.claude/hooks/forbid-system-clock.sh`)
5. `dotnet test` (domain, handler and integration tests, the load test included) with coverlet; ReportGenerator builds the report, uploaded as the `coverage-report` artifact (the only shared copy: the report is not committed, D46), and writes its summary to the run's summary page; the run fails unless domain and handler coverage is **100 %** of lines and branches
6. Makes this run's development credentials (`dotnet run --project tools/CampusCanteen.Seed --no-build -- --dev-accounts`: random, each value masked in the log, D69), starts the API on a temporary SQLite file and runs the Postman collection with Newman 6.2.3 and `-g .dev-accounts.postman_globals.json`, **twice on the same database** (the collection must be re-runnable, `postman-newman` skill); the API log is printed when a step fails

**Frontend build, specs, end to end** (D30, `frontend-testing` skill), in `frontend/`, inside the container `mcr.microsoft.com/playwright:v1.64.1-resolute` (D39: Chromium and its libraries come with the image; its tag equals `@playwright/test` in `package.json`):

1. `actions/setup-dotnet@v6` (the end-to-end tests start the API) and `actions/setup-node@v7` with Node 24 and the npm cache keyed on `package-lock.json`; `npm ci`; then `npm audit --audit-level=high --omit=dev` fails the job on a production package with a known high or critical vulnerability (the dev tools never reach the browser; D69, F3)
2. `npm run lint` (ESLint with angular-eslint, D69: no error and no warning), then `npm run build` (strict templates, so a template type error fails it)
3. `npm test`: the Vitest specs with a coverage summary in the log (reported, no gate); `scripts/coverage-summary.mjs` writes it to the run's summary page too, and `frontend/coverage/` is uploaded as the `frontend-coverage-report` artifact
4. `dotnet build` of the API, the run's own development credentials (`--dev-accounts`, as in the API job; the API and the tests read `.dev-accounts.json`, D69), then `npm run e2e` with the image's Chromium (nothing to install): Playwright starts the API on its own fresh database (a `00:00` cutoff) and the dev server, so it never shares data with Newman. On a failure, Playwright's HTML report and traces are uploaded as the `playwright-report` artifact
5. `npm run e2e:late`, the late run (Sprint 8 item 5): Playwright starts the API again on another fresh database with a `23:59` cutoff, so today's order can be picked up and rated; its report and traces (`playwright-report-late`, `test-results-late`) go into the same artifact

**Artifacts and logs (D34).** Storage for a private repository's artifacts is limited, so nothing is kept long:

| What | Kept |
| --- | --- |
| `coverage-report` and `frontend-coverage-report` (every run) | 7 days (`retention-days` in `ci.yml`) |
| `playwright-report` (only when the frontend job fails) | 5 days |
| Any other artifact, and every run log | 14 days (repository setting *Settings → Actions → General → Artifact and log retention*) |

GitHub deletes an artifact when it expires, so space frees itself. Delete one sooner by hand from the run's page, or with `gh api -X DELETE repos/IntCommandNew/campus-canteen/actions/artifacts/<id>`. The npm cache is Actions *cache*, not artifact storage: GitHub evicts it on its own after 7 days unused.

Tests run in the default Debug configuration, as on our laptops, so the coverage CI measures is the coverage we measure. Building the same checks locally: README §17.

Decisions are recorded in §15 and as ADRs in `docs/adr/` (`NNN-title.md`, `NNN` = the D number: status, date, context, decision, consequences). A new decision gets both in the same PR; a decision that replaces another marks the old ADR **Superseded** and links to it. If it isn't in an ADR or this README, it wasn't decided.

---

## 14. Risks

| # | Risk | Likelihood | Impact | Mitigation | Owner |
| --- | --- | --- | --- | --- | --- |
| 1 | ML.NET packages do not work as expected on the .NET version we target | Low | High | Spike A (§16) on .NET 10; on .NET 11, ML.NET 6.0.0 checked against the .NET 10 sweep (D50); pin a working version; worst case the API ships with the baseline forecaster | M5 |
| 2 | SSA does not beat the baseline | Medium | Low | That is an accepted outcome: document it, serve the baseline, explain why | M5 |
| 3 | Concurrency tests are flaky on SQLite (in-memory shared cache under parallel load) | Medium | High | Deterministic two-context test as the main proof; Spike B; temp-file + WAL fallback for the load test; run load test 20× | M3 |
| 4 | Time-zone / DST bugs around the 10:00 cutoff | Medium | Medium | `TestClock` with a configurable zone; tests on both sides of each DST switch; UTC storage | M2, M3 |
| 5 | Migration merge conflicts | High | Medium | Single migrations owner (M1); model changes requested through issues | M1 |
| 6 | A member is unavailable (exams, illness) | Medium | High | Reviewer is the backup owner; small PRs; nothing lives only on a laptop | All |
| 7 | Scope creep (payments, notifications, more than one canteen); since Sprint 5, accounts (D42) and the redesign (D43) make that sprint the largest | Medium | High | §3 "Out of scope" holds unless a decision changes it (payments came in with D66 in Sprint 8, a sprint with no other large item but the profile); new ideas go to a `later` label; each sprint item ships as its own PR, so what is unfinished at a sprint's end moves to the next sprint whole | M1 |
| 8 | EF Core SQLite limitations (e.g. `DateTimeOffset` or `decimal` comparisons and aggregates in queries) | Medium | Medium | Store UTC `DateTime`; report on integer portions; check the EF Core SQLite limitations page in Spike B | M1, M4 |
| 9 | End-of-semester crunch before the February presentation | High | High | Every weekly sprint ends shippable; the brief backlog (§12) is pulled into sprints as early as they allow; the winter break is buffer, not plan | All |
| 10 | Skills generate wrong or inconsistent code, and we may not hand-fix it | High | High | Specific rules and a small output example in every `SKILL.md`; start each skill early in the sprint; iterate and log in `PROMPTS.md` | Skill owners |
| 11 | From Sprint 3 nobody sets our sprints, so the brief backlog slips toward February | Medium | High | Plan each sprint at its start from the backlog (§12) with owners and a milestone; check the remaining backlog against the weeks left at every sprint start | M1 |
| 12 | ML.NET's time series needs Intel MKL, which ships for x64 only: SSA may not load on an ARM64 laptop (Apple Silicon, Windows on ARM). On Linux x64, MKL also needs Intel's OpenMP runtime (`libiomp5.so`), which ML.NET does not ship (found on CI, 11 Nov 2026; still true of ML.NET 6.0.0, D50) | Low | Low | Our laptops and CI are x64 (Spike A); `libiomp5.so` comes from Intel's NuGet package, copied next to MKL (D40); on ARM64, or if MKL still cannot load, the forecaster returns `Forecast.ModelUnavailable` and the API serves the baseline (§8.3), which still answers the brief's question | M5 |

---

## 15. Decisions

Every decision we took, in force unless marked **Superseded**. Each ID links to its architecture decision record in `docs/adr/` (`NNN` = the D number), which holds the context, the decision and its consequences; this table is the index. A new decision gets its row here and its ADR in the same PR, and IDs are never renumbered.

| ID | Question | Decision |
| --- | --- | --- |
| [D1](docs/adr/001-retry-once-on-a-concurrency-conflict.md) | Retry automatically on a `Version` conflict? | Yes, **once** (after resetting the Unit of Work), then 409 |
| [D2](docs/adr/002-slot-capacity-as-a-counter-with-a-token.md) | How to enforce slot capacity (R3)? | `PickupSlot` counter with a concurrency token (not a count query) |
| [D3](docs/adr/003-pickup-hours-and-window-capacity.md) | Pickup hours and N per window | 12:00–15:00 in 15-minute windows, N = 20, set in `Canteen:PickupStartLocal`, `PickupEndLocal`, `PickupWindowMinutes` and `MaxOrdersPerWindow` (validated at startup: the hours hold a whole number of windows). `GetCanteenSettings` serves them, and the manager's Menus page builds a new menu's default slots from them; the API enforces the slots a menu is published with (R3), so a menu may still use others |
| [D4](docs/adr/004-one-active-order-per-student-per-day.md) | Limit of one order per student per day? | Yes (simple, prevents hoarding); rule R11, always on: the handler checks it and a filtered unique index enforces it. The planned `Canteen:OneOrderPerStudentPerDay` flag was removed: a setting cannot switch an index off |
| [D5](docs/adr/005-forecast-the-total-first.md) | Forecast target: total or per dish? | Total first; per dish only as a stretch (taken in Sprint 5 as a share of the total, D45) |
| [D6](docs/adr/006-what-counts-as-demand.md) | What counts as demand in the series? | `Placed` + `PickedUp` + `NoShow` |
| [D7](docs/adr/007-business-rules-are-422-conflicts-are-409.md) | HTTP code for "orders closed" | 422 (rule), keep 409 for conflicts |
| [D8](docs/adr/008-no-show-keeps-the-portions.md) | Does `NoShow` return portions? | No |
| [D9](docs/adr/009-commit-the-trained-model.md) | Commit `demand-model.zip` or build it in CI? | **Superseded by D36:** there is no model file. Was: commit the small model trained on synthetic data, with its data hash and parameters in `models/README.md` |
| [D10](docs/adr/010-student-identity-without-authentication.md) | Student identity without authentication | **Superseded by D42.** Was: `studentId` in the route/body; documented limitation; the frontend kept a random id per browser in `localStorage` (D30). Since B2 the student is the signed-in account |
| [D11](docs/adr/011-ordering-for-a-future-date.md) | Can a student order for a future date? | Yes, for any published menu, until the cutoff of that date (R1) |
| [D12](docs/adr/012-route-for-the-menu-of-a-date.md) | Route of `GetDailyMenu` (by date) next to `GetDailyMenuById` | `GET /api/v1/daily-menus/by-date/{date}`, so it never clashes with `/{id}` |
| [D13](docs/adr/013-repositories-report-errors-as-results.md) | How do repositories report a missing item or a duplicate `Id`? | **Decided:** `Result<T>` (`NotFound` / `Conflict`) everywhere, never `null` or an exception |
| [D14](docs/adr/014-version-token-maintained-by-ef-core.md) | Who maintains the `Version` concurrency token? | **Decided:** EF Core, as a `Guid` shadow property renewed in `SaveChangesAsync`; not part of the domain. On `DailyMenuEntry` and `PickupSlot` (the stock the brief's hard rule protects) and, since Sprint 4, on `Order` (so two status transitions of one order cannot both succeed, Sprint 3 review); dish edits (`MenuItem`) are last-write-wins |
| [D15](docs/adr/015-a-dish-on-a-menu-cannot-be-deleted.md) | Deleting a menu item that is on a menu | **Decided:** 409 `MenuItem.InUse` (R13); deactivate through `UpdateMenuItem` instead |
| [D16](docs/adr/016-separate-projects.md) | One web project with folders, or separate projects? | **Decided:** separate `Api` / `Domain` / `Infrastructure` / `Forecasting` projects; the domain has one folder per aggregate |
| [D17](docs/adr/017-url-versioning.md) | Is the API versioned? | **Decided:** yes, URL-segment versioning: every route under `/api/v1`, a breaking change gets `/api/v2`. The brief's forecast route `GET /api/menu/forecast` is also kept as an alias of `/api/v1/menu/forecast` |
| [D18](docs/adr/018-price-rounding.md) | How are prices rounded, and is the rule checked before or after rounding? | **Decided:** rounded to 2 decimals, midpoint away from zero (2.345 → 2.35), and "price > 0" (R12) is checked on the rounded value, so 0.004 is rejected |
| [D19](docs/adr/019-isolation-of-the-in-memory-repositories.md) | What isolation do the Sprint 1 in-memory repositories give? | **Decided:** none: `GetById` returns the stored instance and the endpoint changes it in place, so `Update` only confirms the item still exists. `DailyMenu.Update` swaps in new lists instead of clearing the old ones, so a concurrent read never sees a half-updated menu. Real isolation and R5 arrive with EF Core (a `DbContext` per request and the `Version` token, Sprint 2). **Superseded in Sprint 2:** the in-memory store was removed |
| [D20](docs/adr/020-code-after-sprint-2.md) | How do we write code after Sprint 2? | **Superseded by D26.** Was: by hand or with a skill, whichever fits the task. The skills-only rule and `PROMPTS.md` were a Sprint 2 requirement; from Sprint 3 the teacher no longer requires them |
| [D21](docs/adr/021-entities-create-their-own-ids.md) | Who creates an entity's id, and how? | **Decided (Sprint 2, teacher feedback):** the entity's own factory, with `Guid.CreateVersion7()` (time-ordered, index-friendly). No id is accepted from outside the domain. EF Core maps every key with `ValueGeneratedNever()` |
| [D22](docs/adr/022-cyclomatic-complexity-at-most-10.md) | How complex may a method be? | **Decided (Sprint 2, teacher feedback):** cyclomatic complexity of at most 10 per method, enforced by CA1502 through `CodeMetricsConfig.txt` as a build error |
| [D23](docs/adr/023-ensurecreated-before-migrations.md) | How is the SQLite database created? | **Decided:** Sprints 2–4: `EnsureCreated` at startup, and a schema change meant deleting the local `canteen.db`. **Since Sprint 5:** EF Core migrations in `CampusCanteen.Infrastructure/Persistence/Migrations`, applied at startup by `MigrateDatabase()` (API, Seed tool, integration tests, end-to-end runs). Only M1 creates them (`dotnet ef`, denied to Claude); a model change without its migration fails at startup. A `canteen.db` made by `EnsureCreated` is deleted once |
| [D24](docs/adr/024-place-order-201-without-location.md) | Where does `PlaceOrder`'s 201 point? | **Decided (Sprint 3):** nowhere: the 201 carries the order in its body and has no `Location` header. The brief has no endpoint that reads one order back, and a link to a route that does not exist would be a dead link; a student's orders are read with `GetMyOrders` (backlog) |
| [D25](docs/adr/025-m1-may-merge-own-prs.md) | Who may merge a PR without an approval? | **Decided (Sprint 3, until M1 changes it):** M1, the only repository admin, may merge their own PRs without waiting for a review (`main`'s protection no longer applies to admins). Every other PR still needs 1 approval. M1 still opens a PR with the template for every change |
| [D26](docs/adr/026-how-we-use-the-skills.md) | How do we use the skills from Sprint 3 on? | **Decided (Sprint 3, our choice):** skills for the important, repeated work (slices, persistence, tests, reviews); small or one-off tasks need no skill, and code may be edited by hand. When a skill gives wrong output, the skill is fixed too. `PROMPTS.md` is the general log of skill changes and of lessons from runs, so later runs learn from earlier mistakes. `REVIEW.md` gets one `code-review` entry at every sprint end. Every skill starts with a *Context* section (the teacher's advice), kept true in the same PR as the code. Replaces D20 |
| [D27](docs/adr/027-get-my-orders-paging-and-order.md) | How does `GetMyOrders` page and sort? | **Decided (Sprint 3):** pages of `Canteen:OrdersPageSize` orders (20), `page` from 1; newest menu date first, then the most recently placed, then the id, so pages never overlap. `from`/`to` filter the menu date, inclusive. A student with no orders, or a page after the last, gets `200` with an empty list; an empty student id, `from` after `to` or `page` below 1 is a `400` (`Order.StudentRequired`, `Order.InvalidDateRange`, `Order.InvalidPage`). Every status is listed, cancelled orders included; dishes carry their current name, `null` if the dish is gone |
| [D28](docs/adr/028-what-the-daily-report-shows.md) | What does `GetDailyReport` show? | **Decided (Sprint 3):** for one menu date (`GET /api/v1/reports/daily?date=`), every dish on the menu by name with its stock (`portionsTotal`, `portionsLeft`) and the portions ordered, split into still to collect, picked up and no-show; the day's totals; every pickup slot with capacity and bookings. Portions are counted as D6 counts demand: cancelled orders never count, no-shows do. The counting rule is one Infrastructure query (`DemandQueries.CountedLines`) that the forecast's daily series reuses. No menu that day is `404 DailyMenu.NotFound`; no date is `400 DailyMenu.DateRequired` |
| [D29](docs/adr/029-sqlite-under-parallel-requests.md) | How does SQLite take parallel requests? | **Decided (Sprint 3, Spike B):** every connection unpooled (`UseCanteenSqlite` sets `Pooling=False`), in SQLite's default journal mode, each `DbContext` on its own connection. With pooling, the reset of a connection returned to the pool failed now and then under load (`SQLite Error 5`), a 500; WAL failed more often. Microsoft.Data.Sqlite retries a locked write for up to 30 s. The load test (§9.3) runs on a file database like `canteen.db` and on shared-cache in-memory SQLite |
| [D30](docs/adr/030-the-frontend-is-in-scope.md) | Is a UI part of the project? | **Decided (Sprint 4):** yes. The desktop Angular frontend from #45 is in scope (it was out of scope in §3 until then). It is a client of the `/api/v1` routes only and adds no business rule; desktop browsers only, no authentication (a student id per browser, D10). It is built in CI like the API. Since Sprint 5 it is for phones too (D43) and everyone signs in (D42) |
| [D31](docs/adr/031-the-ui-takes-the-clock-from-the-api.md) | How does the UI know the cutoff and "today"? | **Decided (Sprint 4):** from the API, `GET /api/v1/canteen/settings` (`GetCanteenSettings`, a query over `CanteenClock`): time zone, `orderCutoffLocal`, the canteen's `today` and `todayOrdersClosed`. The UI never uses the browser's clock or a hardcoded 10:00, so a changed `Canteen:OrderCutoffLocal` changes the UI too, and a browser in another time zone sees the canteen's day. **Sprint 5 (A3):** the response adds `nowLocal`, and the UI counts down to today's cutoff from it, adding only the time elapsed since the answer (`performance.now()`, never the wall clock) and asking the API again at zero |
| [D32](docs/adr/032-angular-22.md) | Which Angular version does the frontend use? | **Decided (Sprint 4):** Angular **22** (latest), upgraded from 19 one major version at a time with `ng update` (19 → 20 → 21 → 22), every test green after each step. 19 was out of support, and `npm audit` reported 45 vulnerabilities (2 critical, 16 high); after the upgrade and Playwright 1.64.1, 0. The upgrade keeps the app's behaviour: zone-based change detection (`provideZoneChangeDetection()`), `ChangeDetectionStrategy.Eager` on every component, the XHR HTTP backend (`withXhr()`). It turns **strict template checking on** (the migration's own config did not build). Karma stayed the spec runner at first; **superseded in part by D33** (Vitest, and the new defaults instead of the pinned ones) |
| [D33](docs/adr/033-vitest-and-angular-defaults.md) | Which test runner and change-detection model does the frontend use? | **Decided (Sprint 4):** Angular's current defaults. Specs run on **Vitest** (Angular's `unit-test` builder, jsdom, no browser) instead of Karma, which Angular 22 calls legacy: 67 specs in about 5 s, no Chrome on laptops or CI, and `npm ci` prints no deprecation warning. The app is **zoneless** (no `zone.js`), components are **OnPush** (Angular 22's default) and HttpClient uses `fetch`. Under OnPush and zoneless, everything a template reads is a signal: the publisher page's form values and selected dishes became signals |
| [D34](docs/adr/034-short-ci-artifact-lifetimes.md) | How long are CI artifacts and logs kept? | **Decided (Sprint 4):** briefly, so the private repository's storage never fills: `coverage-report` 7 days, `playwright-report` (uploaded only when the frontend job fails) 5 days, and the repository's retention for every other artifact and all logs lowered from 90 to 14 days. Expired artifacts are deleted by GitHub; the 17 older ones were deleted when this was set |
| [D35](docs/adr/035-ssa-parameters-and-fallback.md) | Which SSA parameters, and when does the forecast fall back? | **Decided (Sprint 4, Spike A):** `ForecastBySsa` with `windowSize` 10 (two working weeks), `seriesLength` 60, `trainSize` = the real history length, `horizon` 5, `confidenceLevel` 0.95, from `Microsoft.ML` / `Microsoft.ML.TimeSeries` 5.0.1 (6.0.0 since D50, same results). The forecaster counts the real working-day series and serves the seasonal-naive baseline when it has 20 days or fewer (ML.NET would otherwise forecast zeros without an error) or when ML.NET fails to load (x64-only MKL). There is no model file (D36) |
| [D36](docs/adr/036-fit-ssa-on-fresh-data-in-every-request.md) | Train SSA once (a Train tool and a model file) or in every request? | **Decided (Sprint 4):** in every request. An SSA model forecasts the days after its own training data, so a saved model is wrong as soon as a working day passes since it was trained; fitting takes about 1 ms (Spike A). The API reads the current series and fits `ForecastBySsa` inside `GetDemandForecast`. The Train tool, `models/demand-model.zip` and D9 are dropped: they were our plan, copied from the brief's general architecture and CampusMarket's price model; the brief's CampusCanteen section asks for SSA, a seed script, the endpoint and the evaluation against the baseline, which all remain |
| [D37](docs/adr/037-forecast-log.md) | What do we log for the teacher's AI request? | **Decided (Sprint 4):** what the forecast already has, nothing invented: one `ForecastLogs` row per forecast request (request, model used and fallback reason, outcome, times, result, machine), written as telemetry outside the unit of work (§10.8). The request was informal and optional; no endpoint or screen, exported when asked |
| [D38](docs/adr/038-no-orders-at-the-ends-is-no-data.md) | A working day without orders in the forecast's history: zero demand or no data? | **Decided (Sprint 4):** at the ends of the history, no data: those days are dropped and the forecast counts its steps from the last day with orders. A smoke test showed why: after 10:00 on a day with no menu, today entered the history as 0 and the baseline forecast 0 portions for the same weekday next week. A day without orders inside the range still counts as 0 (rare: a weekday with no menu that is not in `Canteen:Holidays`) |
| [D39](docs/adr/039-frontend-ci-job-in-the-playwright-image.md) | How does the frontend CI job get its browser? | **Decided (Sprint 4):** the job runs inside Microsoft's Playwright image, `mcr.microsoft.com/playwright:v1.64.1-resolute`, which holds Chromium and every library it needs, so no step installs packages from Ubuntu's mirrors. `npx playwright install --with-deps` had made the job depend on them, and when the runners could not resolve those mirrors (11 Nov 2026) it failed after 11 minutes, twice. The image tag always equals `@playwright/test` in `frontend/package.json`; they are bumped together |
| [D40](docs/adr/040-intel-openmp-from-nuget-for-linux.md) | How does SSA run on Linux, where ML.NET's MKL needs `libiomp5.so`? | **Decided (Sprint 4):** from Intel's NuGet package `intelopenmp.devel.linux` (Intel Simplified Software License, `THIRD-PARTY-NOTICES.md`): `CampusCanteen.Forecasting` copies its `libiomp5.so` into `runtimes/linux-x64/native/`, next to `libMklImports.so`, which loads it from its own folder (`RPATH $ORIGIN`). No apt and no custom image: it arrives with `dotnet restore`, in CI and in any Linux build or publish. A container with the SDK and OpenMP was considered first (no public image has both, so it would have needed apt again or an image of our own) |
| [D41](docs/adr/041-the-ui-design-memphis-on-a-tray.md) | What should the UI look like? | **Superseded by D43.** Was (Sprint 4): *Corporate Memphis served on a canteen tray*, made with the `frontend-design` skill after its critique found the first UI close to generated-design defaults (an orange near the flagged terracotta, identical shadowed cards, all-caps eyebrows, an unloaded font): six named colours (`tile`, `ink`, `tray`, `mint`, `mustard`, `tomato`), Bricolage Grotesque and Instrument Sans bundled from `@fontsource-variable` (OFL, no CDN), ink outlines instead of shadows, the cart as a **meal ticket** (the one bold element), one flat illustration, a picture per dish, sentence case, visible keyboard focus. Desktop only still (D30). The tokens live in `tailwind.config.js` and README §8.5 |
| [D42](docs/adr/042-accounts-and-roles.md) | Who signs in, and how are roles enforced? | **Decided (Sprint 5), supersedes D10:** everyone signs in, in four roles: student, canteen manager, counter staff, administrator. Only students register; the other accounts are seeded (SYNTHETIC) and the administrator manages them. Sign-in pages are separate by role where that makes sense, and the administrator gives more than a password. The API enforces the roles (a student only on their own orders, the manager on menus, dishes, forecast and reports, counter staff on pickups and no-shows), and the signed-in student replaces the `studentId` in requests. **Mechanism (B1):** an HTTP-only, `SameSite=Strict` cookie (`CampusCanteen.Auth`, 14 days, sliding), passwords hashed with ASP.NET Core Identity's hasher (PBKDF2), one sign-in route for every role; students register with email, name and password (any valid email); staff accounts are seeded from `Accounts:Seed` in `appsettings.Development.json` (SYNTHETIC, development passwords). **Roles on every route (B2):** every route needs a signed-in account except register, sign-in, sign-out and the canteen settings; policies Student, Manager and CounterStaff per slice (pickups and no-shows counter staff only); the administrator only read like every role until B4a; the student's orders are `GET /api/v1/me/orders`, another student's order is a 404 (R16, §7 *Who may call it*). **Sign-in pages (B3, chosen by M1):** three, one for students (with register), one shared by the manager and counter staff, one for the administrator; an account on another kind's page is signed out again and pointed to its own; the UI's areas are guarded by role. **Administrator (B4a, chosen by M1):** a TOTP second factor (authenticator app, RFC 6238, hand-written on `TimeProvider`, R17); the administrator manages only the canteen staff (create, change between manager and counter staff, deactivate, reactivate; R18); a deactivated or re-roled account's session ends at its next request (the cookie checked against the database on every request). **Amended by D69 (F8):** the seeded staff's passwords and the administrator's secret are generated per machine (`.dev-accounts.json`, gitignored) and per CI run, no longer committed, and an existing seeded account takes them at the next start |
| [D43](docs/adr/043-the-ui-design-the-serving-line.md) | What should the UI look like, now on phones and for every role? | **Decided (Sprint 5), supersedes D41 and D30's desktop-only limit:** *the serving line*, chosen with the `impeccable` skill: each dish is a pan on the canteen's counter whose fill level shows the portions left (R4 made visible), dishes grouped by category, pickup windows in a strict timetable column; brushed steel neutrals with food colours by category as the only saturated colour; light and dark themes following the device; students phone first from 360 px with a bottom bar, the manager desktop first, counter staff tablet first; standard layouts and controls; WCAG 2.2 AA. Built in steps A1 to A4, reviewed in A5; the design's record is `DESIGN.md` (tokens, type pair Archivo and Public Sans, base components), summarised in §8.5; product facts in `PRODUCT.md`. **Amended by D51** (tables, charts, motion, exports) |
| [D44](docs/adr/044-ssa-tuning-and-provider-choice.md) | Which SSA settings should be served after the Sprint 5 tuning sweep? | **Decided (Sprint 5):** window, series length and rank are API settings (`Ai:WindowSize`, `Ai:SeriesLength`, `Ai:Rank`, validated at startup; a rank below the window, passed to ML.NET with its `Fixed` rank selection, without which ML.NET ignores it) and Evaluate sweeps them. On two SYNTHETIC seeds (one with the exam dip moved into the evaluated weeks) none of windows 5, 7, 10, 14 with automatic rank or ranks 1–4 beat the seasonal-naive baseline (§10.6), so the defaults stay (window 10, series 60, automatic rank) and so does `Ai:Provider = Baseline` |
| [D45](docs/adr/045-per-dish-forecast-as-a-share-of-the-day.md) | How is the forecast given per dish? | **Decided (Sprint 5, extends D5):** as a share of the day's total, not a model per dish (a dish's own series has gaps). A dish's weight = the mean, over the history days it was on a menu with orders, of its share of the day's portions × the menu's size (1.0 = an average dish; never served: 1.0). Each target day with a published menu is split over its dishes by weight, largest remainder, so they add up to the day; every active dish's weight is returned too, for a menu not yet published. Display only (R10); no new table; the log keeps the totals. Sold-out days lowered a weight (§10.7) until D47 added the portions turned away to a dish's demand |
| [D46](docs/adr/046-coverage-report-not-committed.md) | Is the coverage report committed? | **Decided (Sprint 5), ends the practice since Sprint 2:** no. Every test change rewrote dozens of its generated files and made merge conflicts. The whole `coverage/` folder is gitignored; the report is built locally (§17) or taken from CI's `coverage-report` artifact (D34), and CI still fails below 100 % (§13). The Sprint 2 deliverable stays in that sprint's history; §18 asks for coverage in CI, not a committed report |
| [D47](docs/adr/047-demand-a-sold-out-dish-turned-away.md) | How is the demand a sold-out dish turned away counted? | **Decided (Sprint 5, item 6, chosen by M1; amends D45):** `PlaceOrder`'s `DailyMenu.SoldOut` refusals only (a lower bound: the UI already blocks a sold-out dish), once per student, dish and date with the portions asked for, in a `SoldOutRefusals` table written outside the unit of work (as the forecast log, D37), never counting a student who got the dish later that day (R19). Shown as `turnedAway` in the day report; added to a dish's portions in its D45 weight; the daily series (D6), SSA and the baseline unchanged; the Evaluate tool prints them beside its table |
| [D48](docs/adr/048-step-plans-kept-local.md) | Are the step plans in `docs/plans/` committed? | **Decided (Sprint 5, chosen by M1):** no. They are M1's working notes between Claude Code sessions; `docs/plans/` is gitignored and the one committed plan left the repository (it stays in Sprint 5's history). Scope, deliverables and who did what stay in README §12, decisions in §15 and the ADRs; a committed document names a plan, never links it |
| [D49](docs/adr/049-dish-descriptions-and-allergens.md) | Are allergens in scope? | **Decided (Sprint 6 planning, chosen by M1; changes §3):** yes, with a short description per dish. The EU's 14 allergens (Regulation (EU) No 1169/2011, Annex II) as a fixed list, set by the manager in Dishes, validated in the domain; students see them on every dish with a note that the canteen enters them and that a student with an allergy checks at the counter, and "No allergens listed" never reads as "none". Nutrition data stays out. The migration is M1's |
| [D50](docs/adr/050-move-to-dotnet-11.md) | Which .NET and ML.NET versions does the application run on? | **Decided (Sprint 6, item 8, the teacher's task):** **.NET 11** (GA 10 Nov 2026, SDK 11.0.100; a standard-term release, supported to 14 Nov 2028, the same day as .NET 10) with EF Core and ASP.NET Core 11.0.0, and **ML.NET 6.0.0** (from 5.0.1). What had to change: the SDK, the target framework and the `Microsoft.*` versions; two `Microsoft.Extensions.*.Abstractions` references removed from Infrastructure, which .NET 11 now provides itself (NU1510, an error with warnings as errors); ReportGenerator and `dotnet-ef`, which run only on the .NET they ship for, moved to 5.6.1 and 11.0.0; the dependencies ML.NET 6.0.0 and EF Core's design tools still ask for on the .NET 9 and 10 lines (`System.Numerics.Tensors`, `System.CodeDom`, `Microsoft.Bcl.AsyncInterfaces`, `System.Composition`) pinned to 11.0.0, so every app, tool and test runs on .NET 11 alone and no package comes from an older .NET line. No code changed: the 776 tests, Newman (222 requests, 560 assertions, twice), the end-to-end tests (29 runs, twice), the Evaluate sweep and a seeded database give the same results as on .NET 10; coverage stays 100 %, over 506 branches instead of 510, because C# 15 compiles two `or` patterns into one range check each. Intel's OpenMP package (D40) stays: ML.NET 6.0.0 ships the same MKL files. ADR 050 lists every breaking change checked |
| [D51](docs/adr/051-tables-charts-and-motion.md) | How should the UI show records and statistics, move, and let staff take data away? | **Decided (Sprint 6, item 9, the teacher's feedback of 30 Nov; chosen by M1; amends D43):** cards only for a thing a person picks or holds (the student's pans, the ticket); every list of records is a **table** (semantic, a sticky header, numbers right-aligned in the display face; at every width, scrolling sideways in its own frame with the first column sticky below `md`, or compact two-line rows for a short one); every statistic is a **chart** from **Apache ECharts 6.1.0** (Apache-2.0, pinned), drawn as SVG, imported tree-shaken from `echarts/core`, behind one wrapper of ours (`cc-chart`, no `ngx-echarts`) and typed option builders, themed at runtime from the D43 tokens in both themes, with ECharts' `aria` on and the numbers always in text beside the chart. **Motion with meaning** (pans that fill, numbers that count up, charts that grow in, the ticket that prints, a countdown ring, a changed number that pulses once) on new motion tokens (a slower *reveal*, a *count*), all off under reduced motion. **CSV exports** for staff and the administrator, never students: UTF-8 with a BOM, RFC 4180, built in the browser from what the page loaded (one `downloadCsv` helper), except the forecast log (§10.8), which gets a `text/csv` route for the administrator. The map of every page is in ADR 051 |
| [D52](docs/adr/052-forecast-accuracy.md) | How do we measure forecast accuracy for the manager? | **Decided (Sprint 6, FA1):** `GET /api/v1/menu/forecast/accuracy?days=10`, Manager only, default 10 and 5–20 accepted; score the last requested finished working days with orders one day ahead, using the shared `CampusCanteen.Forecasting.Backtest` with the same D6 series and the seasonal-naive baseline. Return the answering forecaster, MAE and MAPE for it and the baseline, and daily actual/forecast rows; MAPE omits zero-ordered days. `Forecast.InvalidAccuracyDays` is 400 and insufficient history is `Forecast.NotEnoughHistory` (422). This read-only route has no `/api` alias or forecast-log write |
| [D53](docs/adr/053-student-email-verification.md) | Who may sign up as a student, and how is the email checked? | **Decided (Sprint 6, item 11, chosen by M1; amends D42, and D17 for route 20):** only an email in `Accounts:StudentEmailDomains` (default `info.uaic.ro`, R23), and the account is added only after a 6-digit code sent to it is verified (R24): `POST /api/v1/accounts/register/code` stores a pending registration (the password and the code only as hashes) and sends the code, `POST /api/v1/accounts/register/verify` creates the account; 15 minutes, a new code after 60 s, 5 wrong attempts. Email leaves through `IEmailSender`: SMTP from configuration, a pickup folder in Development, read back by a Development-only route for Newman and the end-to-end tests. Existing accounts are unchanged; route 20 is retired inside `/api/v1` once the UI uses the new routes. The code is the only email the API sends (§3) |
| [D54](docs/adr/054-the-viewer-picks-each-charts-form.md) | Which form does a chart take, and are there pies? | **Decided (Sprint 6, item 12, chosen by M1; amends D51):** each chart stays one chart, and the viewer picks its form with a *Show as* control among the forms that fit its data; D51's form is the first and the default. A pie or a donut only for the parts of one whole, at most 8 slices (today's portions by status, each dish's share); also bars side by side or 100 %, lines or columns, a window's fill and the forecast's difference. The same numbers are never drawn twice; the table, the summary and the export stay. Remembered per browser, per chart (`localStorage`, no API). Switching morphs the marks, off under reduced motion. A categorical palette of 8 tokens for dish shares |
| [D55](docs/adr/055-real-email-through-mailkit-and-a-team-gmail-account.md) | How does the sign-up code reach a real inbox? | **Decided (Sprint 6, item 13, chosen by M1; amends D53):** live means on our machines, and the sender is a dedicated team Gmail account (`smtp.gmail.com`, 587, STARTTLS, an app password). The SMTP adapter moves from `System.Net.Mail.SmtpClient` to **MailKit** (a timeout, explicit TLS, only the server's failures become `Email.SendFailed`); the message has a text and a minimal HTML part, `Auto-Submitted`, and `From` is the account's own address so DMARC passes. The account comes from user secrets; the `http-live-mail` launch profile is the one switch to real email, and everything else keeps the pickup folder. Another provider later is a change of settings. **Amended by D56:** Gmail drops SMTP password sign-in from us, so the code goes through Gmail's API instead |
| [D56](docs/adr/056-gmail-api-instead-of-smtp.md) | Gmail drops every SMTP password sign-in from us: how does the code reach the inbox? | **Decided (Sprint 6, item 13, chosen by M1; amends D55):** through **Gmail's HTTP API** (`users.messages.send`, the same MIME message, base64url in `raw`) from the same team account, so DMARC still passes. OAuth2 with the scope `gmail.send` only: a refresh token (the consent screen stays in *Testing* with the team account as its only test user, since publishing needs a homepage and a privacy policy, so the token lasts 7 days and is renewed through the Playground before a live use) exchanged for an access token by two plain `HttpClient` calls, no Google package. M1 sets up the Google Cloud project and gets the token once (OAuth 2.0 Playground); the client id, secret and refresh token live in user secrets. `Email:Mode` `GmailApi` for `http-live-mail`; the MailKit SMTP adapter stays for a relay that accepts passwords (the faculty's server, a domain). Failures are `Email.SendFailed` as before |
| [D57](docs/adr/057-the-ui-in-three-languages.md) | Which languages does the UI speak, and how does it switch? | **Decided (Sprint 7, item 1, chosen by M1):** **Romanian, English and French**, English the source. Everything the UI itself says is translated (error codes' messages, allergen names, export headers and page titles included) and dates, numbers and RON amounts take each locale's format; what people typed and the API's `detail` texts are not. Angular's own i18n (`@angular/localize`), the translation **loaded at start** into one build (`loadTranslations` before bootstrap, `LOCALE_ID`, `<html lang>`). The language is the one chosen (`localStorage`), else the browser's if it is one of the three, else English; switching **reloads**, and the cart and a change of order in progress live in `sessionStorage` so they survive it (the cart for a new order moved to the database by D60). On the switch each name follows its flag (Romania, the United Kingdom, France), a drawn SVG, never an emoji (M1, 5 Dec 2026, step L2). Emails in the page's language (`language` on the requests that send one). CI fails on a missing Romanian or French translation; the French is checked by a reader of French before `v1.0.0` |
| [D58](docs/adr/058-password-change-and-reset.md) | How does a person change or recover a password? | **Decided (Sprint 7, item 2, chosen by M1; amends D53 and D42):** a student resets a forgotten one with a 6-digit emailed code by R24's rules (15 minutes, 60 s, 5 wrong codes); asking always answers 202 and a missing reset answers as a wrong code, so no route says whether an email has an account (R25); only an active student gets a code. Every role changes its own password with the current one (R26); the administrator resets a staff password within R18's reach. A changed password gives the account a new **security stamp**, which the per-request session check compares, so every other session ends; the one that changed it gets a new cookie. A `PendingPasswordResets` table and a `SecurityStamp` column (M1's migration) |
| [D59](docs/adr/059-counter-undoes-a-mark.md) | Can counter staff put right a mark set by mistake? | **Decided (Sprint 7, item 3, chosen by M1):** yes, **until the order's day ends**: `PickedUp → Placed` and `NoShow → Placed` by counter staff, only on the order's menu date (`Order.NotOnMenuDate`, 422; from any other state `Order.InvalidTransition`, 409), R27. One slice, `UndoOrderMark` (`POST /api/v1/orders/{id}/undo-mark`, 204). Nothing else moves: a mark never moved stock or the booking, and the forecast's demand (D6) is unchanged. No undo log; no undo of a cancellation |
| [D60](docs/adr/060-the-cart-in-the-database.md) | Where is a student's cart kept? | **Decided (Sprint 7, item 7, chosen by M1; amends D57):** **in the database, one cart per student and menu day**, for a new order: dishes, quantities and the window, saved about half a second after each change and found again after signing out or on another device. It **never holds portions or a window's place** (R3 and R4 are checked when the order is placed). Saving checks the day's menu is open, each dish is on it and the window is one of its slots (R28). Routes 35 `GetCart` (200, an empty cart when there is none) and 36 `SaveCart` (`PUT`, the full cart, 204; empty deletes it; the last save wins). `PlaceOrder` deletes the day's cart in the same save; each save removes the student's carts for past days. A change of a placed order in progress stays in `sessionStorage`. A `Carts` table with the lines as JSON (M1's migration) |
| [D61](docs/adr/061-an-orders-share-of-a-dish.md) | Can one order take every portion of a dish? | **Decided (Sprint 7, item 8, chosen by M1, reversing that day's "no limit"):** no: an order holds at most `max(1, floor(20 % × portions cooked))` of each dish (R29), the share in `Canteen:MaxShareOfDishPercent`. `PlaceOrder`, `UpdateOrder` (the full new list) and `SaveCart` check it (`Order.TooManyPortions`, 422); an older order above it stays until changed. Every menu answer gives each dish's `maxPerOrder` (route 9 as decided, and in Q1 routes 6 to 10, since the student's pages read the range, route 8), so the cart stops there with no rule of its own. A late cancellation can still return up to one order's share too late: accepted. No migration |
| [D62](docs/adr/062-a-limit-on-wrong-sign-ins.md) | How many times can a password be tried? | **Decided (Sprint 7, item 10, chosen by M1; amends D42):** five wrong sign-ins for one email within 15 minutes lock that email's sign-in (R30) until the oldest is 15 minutes old, **the right password refused too**; a wrong password, an unknown email and a wrong administrator code count alike; a success clears the count, and so does a student's password reset (R25; M1, 8 Dec, at S1: the reset shows they read the inbox). Fifty wrong ones from one client address lock that address (wrong ones only, so tests and Newman from `localhost` are not refused; 500 in Development). 429 `Account.TooManySignIns` with `Retry-After`. **In memory**, cleared by a restart (one API instance); the numbers in the canteen's settings. No migration |
| [D63](docs/adr/063-an-email-confirming-a-placed-order.md) | Does a student get an email for an order? | **Decided (Sprint 7, item 11, chosen by M1; amends D53 and D58, which kept notifications out of scope):** **yes, once, when it is placed:** the day, the window, the dishes and the total, in the page's language (an optional `language` on route 12). Sent after the save; a failed send never fails the order. Nothing on a change, a cancel or a mark; no link and no QR code in it |
| [D64](docs/adr/064-a-qr-code-on-the-ticket.md) | How does the counter find an order faster? | **Decided (Sprint 7, item 12, chosen by M1):** the ticket shows a **QR code with the order's id** (`campuscanteen:order:<id>`, drawn by `qrcode`); the counter's *Scan* reads it with the camera through **`jsQR`** (Windows' Chrome has no `BarcodeDetector`). **A scan selects the order's row, never marks it**; an order not on today's list says so; typing a name stays. No API change |
| [D65](docs/adr/065-students-rate-the-dishes-they-picked-up.md) | How does the manager learn what students liked? | **Decided (Sprint 7, item 13, chosen by M1):** a student rates **each dish of their own picked-up order, thumbs up or down, until 7 days after its day**, changeable (R31); no comments. A `DishRatings` table, unique per order and dish, outside the `Order` aggregate (M1's migration); route 42 `RateOrderDishes`; route 16 gives each line its rating; the period report (route 30) and its CSV give each dish its thumbs up and ratings, a dash when none |
| [D66](docs/adr/066-payments-a-prepaid-wallet-or-the-counter.md) | Are orders paid, and how? | **Decided (Sprint 8, item 1, chosen by M1; amends §3, where payments were out of scope):** each order is paid **`Wallet`** (charged from the student's prepaid balance when placed) **or `AtCounter`** (cash on pickup), chosen when placing (`AtCounter` when missing). A `Wallet` aggregate with an append-only ledger, never below zero, guarded by its `Version`; each order line keeps its price. A change charges or refunds the difference, a cancel refunds, a **no-show keeps the charge**, an undo moves no money. Counter staff top up in cash (1–500 RON, audited); the reports give the takings |
| [D67](docs/adr/067-card-top-up-through-stripe-test-mode.md) | Can a student top up by card? | **Decided (Sprint 8, item 1, chosen by M1; extends D66):** yes, through **Stripe Checkout in test mode only**: the app never sees a card; the wallet is credited only by Stripe's signed webhook, once per session; keys in user secrets; the API refuses a live key; `Stripe:Mode` picks the provider: `Fake` in Development (so tests never reach Stripe, keys or not), `Test` with the `http-stripe` profile, `Off` elsewhere; the Stripe CLI forwards webhooks locally |
| [D68](docs/adr/068-a-profile-and-the-students-own-data.md) | What can a person change about their account, and what can a student do with their data? | **Decided (Sprint 8, item 2, chosen by M1; amends D57, D42 and R18):** a profile for every role (display name; **the preferred language stored and used by every email**; a student's hidden allergens kept on the account); a student **downloads all their data** as JSON and **deletes their account** with the current password, refused while an order is to collect or money is left, **its records anonymised, not removed**; the administrator deactivates students too |
| [D69](docs/adr/069-the-teachers-review-of-10-december.md) | What do we do with the teacher's review of 10 Dec 2026 (9.0/10, 0 Critical, 3 Major, 8 Minor)? | **Decided (Sprint 8, item 9, chosen by M1):** **every finding is fixed in Sprint 8** (F1–F9, picked by the teammates). Outside Development the API **enforces HTTPS** (redirect, HSTS, an always-`Secure` cookie, forwarded headers only from configured proxies); the frontend is **linted with angular-eslint** in CI; CI **fails on a high or critical vulnerable package** (NuGet and npm audits) and Dependabot proposes updates weekly; every run **shows both coverage summaries**; **no development password or TOTP secret is tracked** (generated per machine, random per CI run); the README is split into `docs/` chapters **keeping its section numbers** and IDs. The findings kept, with their reasons, are in `REVIEW.md` |

---

## 16. Verify before building

The project brief says plainly that nothing was compiled or checked. Status of each item:

| Item | Status |
| --- | --- |
| ML.NET packages on the target .NET | **Re-checked on .NET 11 (D50, 30 Nov 2026):** `Microsoft.ML` and `Microsoft.ML.TimeSeries` **6.0.0** (11 Nov 2026, .NET Standard 2.0) on .NET 11.0.0, Windows x64 (CI runs the same tests on Linux): the Evaluate sweep (§10.6, 40 variants on two seeds) gives the same MAE to the decimal as 5.0.1 on .NET 10. **Confirmed (Spike A, 10 Nov 2026):** `Microsoft.ML` and `Microsoft.ML.TimeSeries` **5.0.1** (15 Oct 2026; a patch of 5.0.0, .NET Standard 2.0) restore and run on .NET 10.0.12, Windows x64: train, forecast with a 95 % interval, save the model to a `.zip`, load it and forecast again. On 130 SYNTHETIC days with a window of 10: training about 1 ms, load and forecast about 2 ms, the model file about 1 KB. (The spike tried saving a model; the API never does: it fits SSA on fresh data in every request, D36.) `Microsoft.ML.TimeSeries` depends on `Microsoft.ML.Mkl.Redist` (Intel MKL), which ships **x64 only** (win-x64, linux-x64, osx-x64); on an ARM64 machine SSA may not load, and the forecast falls back to the baseline (§8.3, risk 12). **Linux x64 needs one more file (found on CI, 11 Nov 2026):** `libMklImports.so` depends on Intel's OpenMP runtime, `libiomp5.so`, which the package ships for Windows only and the CI runner does not have, so SSA could not load there. It now comes from Intel's NuGet package `intelopenmp.devel.linux`, copied next to MKL (`RPATH $ORIGIN`), D40. |
| `ForecastBySsa` parameters | **Confirmed (Spike A):** `trainSize` must be greater than 2 × `windowSize` (11 days for 5, 21 for 10), `seriesLength` greater than `windowSize`; ML.NET checks the parameter, not the data, so too short a real series silently forecasts zeros. A window of 5 forecast flat; 10 follows the weekly pattern. Values in §10.4. |
| SQLite optimistic concurrency | **Confirmed (Sprint 2):** the SQLite provider does not support database-generated concurrency tokens, so the token is app-managed and set automatically in `SaveChangesAsync` (D14). Proven by committed tests (§9.3, step 1): with two `DbContext`s, the second save of the same dish entry or slot returns `Concurrency.Conflict`. |
| SQLite under parallel requests | **Decided (Spike B, D29):** stable on a file in the default journal mode and on shared-cache in-memory SQLite, once connection pooling is off; with pooling, 3 of 13 full test runs had a 500. WAL failed even on its own (1 run in 20) and is not used. |
| `Europe/Bucharest` time-zone id on Windows, Linux and the CI runner | **Confirmed (Sprint 3):** resolves on Windows (every local run) and on the CI runner (`ubuntu-latest`, Ubuntu 26.04): the app validates it at startup, and every cutoff test passes there. |
| EF Core SQLite query limitations | Check the provider limitations page (Spike B). |
| FluentAssertions licence | 7.x is Apache 2.0; later majors are not. Pin `7.*` (Sprint 2 requirement). |
| Thresholds (10:00, 15 min, N = 20) | Proposals; live in configuration. |
| Training data | None exists yet: everything starts **synthetic** and is labelled so. |

**Spikes** (small throw-away experiments, results written back into this table):

| Spike | Question | Owner |
| --- | --- | --- |
| **A** | Do `Microsoft.ML` + `Microsoft.ML.TimeSeries` restore and run on net10.0, and what is the minimum `trainSize` for `windowSize` 5 and 10? **Done:** yes (5.0.1); more than 2 × `windowSize` (11 and 21 days); use a window of 10, and check the real series length (§10.4) | M5 |
| **B** | Does the `Guid` shadow-property token give a 409 on SQLite with two `DbContext`s (**yes**); does the parallel load test stay stable (**yes, without connection pooling**, D29); does `Europe/Bucharest` resolve on Windows, Linux and CI (**yes**, all three, first CI run of #43)? **Done.** | M3 (with M1) |

---

## 17. Getting started

> Every command below works today.

**Prerequisites:** .NET 11 SDK (11.0.100 or a later 11.0 band, D50), Git, Postman (or `npm i -g newman`), Node.js **22.22.3+ or 24.15+** for the frontend (Angular 22's requirement).

### Run the API and import the Postman collection

1. Run the API: `dotnet run --project src/CampusCanteen.Api` (it listens on `http://localhost:5080`). At startup it creates `canteen.db`, or applies the migrations it has not had yet (D23). A `canteen.db` from before Sprint 5 (made without migrations) stops the start with "table already exists": delete it once.
   - **Development credentials, once per machine (D69, F8):** no staff password or TOTP secret is in the repository. Before the first run, from the repository root: `dotnet run --project tools/CampusCanteen.Seed -- --dev-accounts`. It writes two gitignored files there: `.dev-accounts.json` (the three staff accounts, each with a random password, and the administrator's random TOTP secret; the API reads it in Development, the end-to-end tests too) and `.dev-accounts.postman_globals.json` (the same values for Postman and Newman). It never overwrites them; `--force` makes new ones (every session ends, and the authenticator needs the new secret). Without the file, the API in Development does not start, and says this command. CI makes new random ones for every run.
   - **Sign-in (D42):** in Development the API seeds three SYNTHETIC staff accounts from `.dev-accounts.json` (`manager@`, `counter@` and `admin@canteen.example`; their passwords are in that file). The administrator also gives a 6-digit code (R17): add the file's `TotpSecret` to an authenticator app (most take a key typed by hand). At every start an account that already exists takes the file's password, when its own no longer matches, and its secret (D69), so a database made before keeps working: a staff password changed in the UI goes back to the file's at the next start. Students sign up with a code sent to their email (routes 32 and 33, D53). Postman and Newman keep the sign-in cookie between requests by themselves.
   - **Sign-up codes (D53):** in Development no email leaves the machine: each one is a file in `.mail/` at the repository root (`Email:PickupDirectory`, gitignored), and `GET http://localhost:5080/api/v1/dev/mail/latest-code?to=<email>` answers the last code sent to an address. Only `@info.uaic.ro` emails sign up (R23). Outside Development, either `Email:Mode` `GmailApi` with `Email:Gmail` (below), or `Smtp` with `Email:Smtp:Host`, `Port`, `Security` (`StartTls`, `SslOnConnect` or `None`), `UserName` and `Email:From`, and the password as `Email__Smtp__Password` in the environment or in user secrets, never in a committed file: the API does not start with a setting missing, and its log names which. One line of its log at startup says where email goes.
   - **Real email on your machine (D55, D56):** the code goes through Gmail's API from the team account (Gmail refuses its SMTP sign-in from us, D56). Ask M1, through a private channel, for the OAuth client's id and secret and a refresh token (never put them in a file of the repository), store them once on your machine, then start the API with the `http-live-mail` profile, which sends through Gmail and maps no development mail route. Type each value inside the quotes, with nothing around it:

     ```bash
     dotnet user-secrets set "Email:From" "team-account@gmail.com" --project src/CampusCanteen.Api
     dotnet user-secrets set "Email:Gmail:ClientId" "the client id" --project src/CampusCanteen.Api
     dotnet user-secrets set "Email:Gmail:ClientSecret" "the client secret" --project src/CampusCanteen.Api
     dotnet user-secrets set "Email:Gmail:RefreshToken" "the refresh token" --project src/CampusCanteen.Api
     dotnet run --project src/CampusCanteen.Api --launch-profile http-live-mail
     ```

     `Email:From` is the team account's own address. To show a name too, write `CampusCanteen` followed by the address between `<` and `>`; without the brackets the API refuses to start. Sign up on `/register` with an `@info.uaic.ro` address; the code may land in the spam folder the first time. A refused token or no answer is `Email.SendFailed` (503) on the page, and the API's log says why. Every other way of running the API (the `http` profile, CI, Newman, the end-to-end tests) keeps the pickup folder.
   - **A new refresh token every 7 days (D56):** the Google app stays in *Testing*, so its token lasts 7 days, after which the log says `invalid_grant`. M1 (or whoever holds the team account) gets a new one: open https://developers.google.com/oauthplayground signed in as the team account, the gear icon → *Use your own OAuth credentials* (the client's id and secret), in Step 1 the scope `https://www.googleapis.com/auth/gmail.send` → *Authorize APIs*, in Step 2 *Exchange authorization code for tokens*, then store the *Refresh token* with the third command above. The Google side itself (the Cloud project `CampusCanteen` with the Gmail API, its consent screen in Testing with the team account as test user, a *Web application* client whose redirect URI is `https://developers.google.com/oauthplayground`) is set up once.
   - **Card top-ups (D67):** in Development `Stripe:Mode` is `Fake`: *Continue to payment* on the *Wallet* page pays at once, with no card and no Stripe account (route 48). **For Stripe's real test page on your machine:** make a free Stripe account and stay in its test mode (a sandbox); copy the *Secret key* (`sk_test_…`) from its API keys page; install the [Stripe CLI](https://docs.stripe.com/stripe-cli) and run `stripe login`. Store the keys once, typed in your own terminal and never in a file of the repository, then run three things side by side: the listener, the API with the `http-stripe` profile, and the frontend:

     ```bash
     dotnet user-secrets set "Stripe:SecretKey" "the sk_test_ key" --project src/CampusCanteen.Api
     stripe listen --events checkout.session.completed --forward-to localhost:5080/api/v1/payments/stripe/webhook
     # it prints "Your webhook signing secret is whsec_...": store it too, once
     dotnet user-secrets set "Stripe:WebhookSecret" "the whsec_ secret" --project src/CampusCanteen.Api
     dotnet run --project src/CampusCanteen.Api --launch-profile http-stripe
     ```

     Then top up 50 RON on *Wallet* with the test card `4242 4242 4242 4242`, any future date, any CVC. The listener shows the event answered with 200 and the balance follows within seconds. Without the listener, the payment succeeds at Stripe but no money reaches the wallet. The API's log says at startup who takes card payments. A live key (`sk_live_…`) stops the API from starting in every mode. Every other way of running the API (the `http` profile, CI, Newman, the end-to-end tests) keeps the fake provider, even with the keys stored. Outside Development card top-ups are `Off` unless `Stripe:Mode` is `Test` with the two keys and `Stripe:ReturnUrl` (the UI's wallet page).
   - **Deploying outside Development (D69):** HTTPS is required there (`Security:RequireHttps`, unset in `appsettings.json`, means everywhere but Development; the integration tests set it to `false`, since their test server speaks plain HTTP). Serve HTTPS on port 443, or set `HttpsRedirection:HttpsPort` to the port the redirect should name. Behind a reverse proxy that ends TLS, set `ForwardedHeaders:Enabled` to `true` and list the proxy under `ForwardedHeaders:KnownProxies` (addresses) or `KnownNetworks` (CIDR ranges); nothing else is believed, not even this machine's loopback.
2. In Postman, **Import** `postman/CampusCanteen.postman_collection.json` and `postman/local.postman_environment.json`, and import `.dev-accounts.postman_globals.json` as the globals (the staff passwords and the TOTP secret, D69).
3. Select the `CampusCanteen local` environment (`baseUrl` = `http://localhost:5080`) and run the whole collection, or any one top-level folder, in order. It creates its own data and asks the API for the next free dates, so it can be re-run against the same API as often as you like.

From the command line, with Newman instead of Postman:

```bash
newman run postman/CampusCanteen.postman_collection.json -e postman/local.postman_environment.json -g .dev-accounts.postman_globals.json
```

For the live hard-rule demo, with the Development API running, Newman installed and this machine's credentials made (it reads the same globals file), from the repository root (`-ExecutionPolicy Bypass` because Windows' default policy does not run a local script; it applies to this run only):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File postman/run-hard-rule-demo.ps1
```

The runner creates uniquely named SYNTHETIC demo data, waits until both signed-in students are ready at a local rendezvous, then releases their orders together. Expect one `201`, one `409 DailyMenu.SoldOut` or `409 Concurrency.Conflict`, and `portionsLeft: 0`; the runner fails if the requests did not overlap or if either outcome differs.

### Run the frontend

1. Start the API (above); it must listen on `http://localhost:5080`.
2. `cd frontend`, then `npm ci` (once per clone, and after `package-lock.json` changes).
3. `npm start`, then open `http://localhost:4200`. A student creates an account on the sign-in page (*Create an account*) and orders; the manager signs in at `/staff/sign-in` (`manager@canteen.example`, the development password in `.dev-accounts.json`) to create dishes and publish a menu; counter staff there too, the administrator at `/admin/sign-in` (§8.5). `npm run build` makes the production build in `frontend/dist/`.

- **After 10:00:** today is closed (R1), but a student can order for any later day with a published menu. To order for *today* while testing, run the API with the late-cutoff profile instead of editing `appsettings.json` (so a test value is never committed): `dotnet run --project src/CampusCanteen.Api --launch-profile http-late-cutoff` (cutoff 23:59; in Visual Studio or Rider, pick `http-late-cutoff` from the run menu). Any other cutoff: set `Canteen__OrderCutoffLocal` in the environment. The UI reads the cutoff from the API (D31).
- **Another language (D57):** the app starts in the browser's language when it is Romanian or French, else English; choose another with the switch on a sign-in page, in Me or at the foot of the staff rail (it reloads the page and keeps the cart). To start over from the browser's language, remove `cc.language` from the site's local storage.
- `npm ci` prints no deprecation warning and `npm audit` reports 0 vulnerabilities (D32, D33).

### Run the frontend tests

1. Specs: `cd frontend`, then `npm test` (Vitest, once, with a coverage summary; no browser needed). `npm run test:watch` re-runs on save.
   Translations: `npm run i18n:check` lists every text with no Romanian or French translation, or with other placeholders than the English, and fails if there is one (D57); add the missing ids to `src/locale/messages.ro.json` and `messages.fr.json`.
   Lint: `npm run lint` (ESLint with angular-eslint, D69) must end with no error and no warning; CI runs it before the build.
2. End to end: `npx playwright install chromium` once (or set `E2E_CHANNEL=chrome` or `msedge` to use an installed browser), then `npm run e2e`. It starts the API on a fresh temporary database and the dev server, unless they are already running. The tests sign the staff in with this machine's `.dev-accounts.json` (§17, D69; `E2E_DEV_ACCOUNTS` points at another), so make it first.
3. The late run: `npm run e2e:late` (with the same `E2E_CHANNEL`). It starts its own API with a 23:59 cutoff on another fresh database, so stop any API on port 5080 first; it refuses to reuse one.

### Run the tests and get the coverage report

1. Run all tests: `dotnet test`
2. Collect coverage of the domain and handlers: `dotnet test --collect:"XPlat Code Coverage" --settings tests/coverage.runsettings --results-directory coverage/raw`
3. Restore ReportGenerator and `dotnet-ef` (local tools, once per clone): `dotnet tool restore`
4. Build the report: `dotnet reportgenerator -reports:"coverage/raw/**/coverage.cobertura.xml" -targetdir:coverage/report -reporttypes:"Html;TextSummary"`
5. Open `coverage/report/index.html` (or read `coverage/report/Summary.txt`). Delete `coverage/raw/` first for a clean report. The report stays local (D46); a CI run's copy is its `coverage-report` artifact.

### Full setup

```bash
git clone https://github.com/IntCommandNew/campus-canteen.git
cd campus-canteen

dotnet build
dotnet test

# 1. generate SYNTHETIC history (26 weeks, fixed seed) into src/CampusCanteen.Api/canteen.db; about 2 minutes.
#    Options: --weeks 1..52, --seed n, --exam-weeks 1-based,comma-separated, --db <path>, --settings <appsettings.json>.
#    The default exam dip is weeks 5 and 6; --exam-weeks overrides it. It refuses a range that already
#    has menus: stop the API and delete canteen.db first.
dotnet run --project tools/CampusCanteen.Seed -- --weeks 26 --seed 42

# 2. compare SSA with the baseline on that history: MAE by week and weekday, and which one wins (read-only, seconds).
#    Options: --weeks 1..20, --window n / --windows n,n, --series n / --series-lengths n,n,
#    --rank n|auto / --ranks n|auto,n, --db <path>, --settings <appsettings.json>.
dotnet run --project tools/CampusCanteen.Evaluate -- --weeks 6

# 3. run the API (it fits SSA on the current data at every forecast request, D36)
dotnet run --project src/CampusCanteen.Api
```

**Configuration** (`src/CampusCanteen.Api/appsettings.json`). `Ai:Provider` is `MlNet` (SSA), `Baseline` or `Fake`; the committed value stays `Baseline` after the Sprint 5 sweep (D44, §10.6), and `Ai__Provider=MlNet` in the environment tries SSA locally. `Ai:WindowSize`, `Ai:SeriesLength` and nullable `Ai:Rank` configure the SSA variant and are validated at startup; `Ai:HistoryWorkingDays` must be at least twice the window plus one. `Ai:HostLabel` names your machine in the forecast log (§10.8), so set it to something like "M1 laptop". `CanteenOptions` binds every `Canteen` key and validates them at startup, so a bad value stops the API before it serves: `TimeZone` must be a time-zone id known to the machine, `OrdersPageSize` is 1..100, `PickupWindowMinutes` 1..180, `MaxOrdersPerWindow` 1..1000, `MaxShareOfDishPercent` 1..100 (R29, D61), `SignInFailuresPerEmail` 1..100, `SignInFailuresPerAddress` 1..10000 and `SignInLockMinutes` 1..1440 (R30, D62; `appsettings.Development.json` raises the address's count to 500, since Newman and the end-to-end tests fail sign-ins on purpose, all from `localhost`, and 50 would lock it after a few runs), and `PickupEndLocal` must come after `PickupStartLocal` by a whole number of windows (D3). The pickup keys are the defaults the manager's Menus page builds a new menu's slots from; the Seed tool keeps its own 12 windows from 12:00, part of its SYNTHETIC model.

```json
{
  "ConnectionStrings": { "Canteen": "Data Source=canteen.db" },
  "Canteen": {
    "TimeZone": "Europe/Bucharest",
    "OrderCutoffLocal": "10:00",
    "PickupStartLocal": "12:00",
    "PickupEndLocal": "15:00",
    "PickupWindowMinutes": 15,
    "MaxOrdersPerWindow": 20,
    "MaxShareOfDishPercent": 20,
    "OrdersPageSize": 20,
    "SignInFailuresPerEmail": 5,
    "SignInFailuresPerAddress": 50,
    "SignInLockMinutes": 15,
    "Holidays": [ "2026-06-01", "2026-11-30", "2026-12-01", "2026-12-25", "2026-12-26", "2027-01-01", "2027-01-02", "2027-01-06", "2027-01-07" ]
  },
  "Ai": {
    "Provider": "Baseline",
    "WindowSize": 10,
    "SeriesLength": 60,
    "Rank": null,
    "HistoryWorkingDays": 130,
    "HostLabel": "unnamed"
  }
}
```

---

## 18. Final deliverables checklist

- [ ] 18 slices (9 business + `GetDemandForecast` + 8 CRUD) merged, each meeting the Definition of Done
- [ ] Every teacher sprint's deliverables in §12 ticked, before the final presentation (~February 2027)
- [ ] Hard rule proven: deterministic test, load test and a live Postman demo
- [ ] Domain, handler and integration tests green in CI; 100 % coverage of domain and handlers
- [ ] Postman collection with ≥ 3 requests per slice and every error code, run by Newman in CI
- [ ] `.claude/skills/` (9 skills), `PROMPTS.md`, `REVIEW.md`
- [ ] Seed and Evaluate tools working from a clean clone
- [x] Evaluation table in §10.6 filled in, with an honest comparison against the baseline and the data marked SYNTHETIC (run 1 and the Sprint 5 sweep of window and rank on two seeds)
- [x] ADRs for every decision in §15 (kept up to date with each new decision)
- [ ] `v1.0.0` tag and release notes
- [x] Frontend: the student and publisher flows work against the API, with specs and end-to-end tests, built and tested in CI
- [ ] Demo rehearsed; every member presents their own slices

---

*Binding sources: project brief "5 new projects with an AI module" (F. Olariu, Oct 2026) and the teacher's assignments for Sprints 0–2 (§12). Everything else in this README is our plan, including the sprints from Sprint 3 on: rules and thresholds can be changed by the team, and every change is recorded as an ADR.*
