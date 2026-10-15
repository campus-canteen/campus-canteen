# CampusCanteen

> Lunch pre-orders for the campus canteen. Students pick lunch in the morning and collect it in a fixed 15-minute window; the kitchen gets a **demand forecast** (ML.NET, SSA time series) for the next working days.

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![EF Core + SQLite](https://img.shields.io/badge/EF%20Core-SQLite-003B57) ![ML.NET](https://img.shields.io/badge/ML.NET-TimeSeries%20(SSA)-blue) ![Team](https://img.shields.io/badge/team-5%20people-success) ![Status](https://img.shields.io/badge/status-planning-orange)

**Stack:** .NET 10 minimal APIs · vertical slices · hand-written CQRS handlers · Repository + Unit of Work · EF Core with SQLite · `Result<T>` for expected errors · `TimeProvider` for every clock-dependent rule · xUnit with hand-written fakes · Postman collections for API tests · ML.NET (`Microsoft.ML.TimeSeries`, `ForecastBySsa`).

**Shape:** 3 aggregates · 9 business slices · 1 hard concurrency rule · 1 AI slice.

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
12. [Project plan and timeline](#12-project-plan-and-timeline)
13. [How we work](#13-how-we-work)
14. [Risks](#14-risks)
15. [Open decisions](#15-open-decisions)
16. [Verify before building](#16-verify-before-building)
17. [Getting started](#17-getting-started)
18. [Final deliverables checklist](#18-final-deliverables-checklist)

---

## 1. The problem in one paragraph

Every day the canteen cooks too much of one dish and runs out of another, and students queue for 30 minutes at 13:00. **CampusCanteen** lets a student pre-order lunch from the day's menu until **10:00**, choose a **15-minute pickup window**, and collect a ready tray. Portion stock is enforced in real time, so two students can never get the last portion of the same dish. On the kitchen side, the manager sees a daily report and a **forecast of portions for the next 5 working days**, which helps decide how many portions to put on tomorrow's menu. The forecast is only a suggestion: it never changes stock on its own.

---

## 2. Team and responsibilities

Ten slices (9 business + 1 AI), five people: every member owns their slices **end to end** (endpoint, handler, domain rules, tests, Postman requests) plus **one cross-cutting area**. Most members have two slices; Member 4 has three small ones, and the AI owner has one slice that comes with three console tools.

| Member | Role | Slices owned | Cross-cutting ownership | Reviews PRs of |
|---|---|---|---|---|
| **Member 1** | Tech lead & integrator | `CreateMenuItem`, `GetMyOrders` | Solution skeleton, `Result<T>`/`Error`, CQRS interfaces, Repository + UoW, `DbContext` & **migrations**, CI, releases | Member 3 |
| **Member 2** | Menu owner | `PublishDailyMenu`, `GetDailyMenu` | `DailyMenu` aggregate, portion stock, **pickup slots** & capacity, working-day calendar | Member 4 |
| **Member 3** | Ordering & concurrency owner | `PlaceOrder`, `CancelOrder` | `Order` aggregate, `Version` concurrency tokens, **hard-rule tests**, conflict → 409 mapping | Member 1 |
| **Member 4** | Fulfilment & reporting owner | `MarkPickedUp`, `MarkNoShow`, `GetDailyReport` | Order state machine transitions, read-side projections, **Postman collection** & Newman in CI | Member 2 |
| **Member 5** | AI/ML owner | `GetDemandForecast` | `IDemandForecaster` port + fakes, **Seed / Train / Evaluate** tools, evaluation section of this README | Member 2 (pair on tuning) |

Rules of thumb:

- **Bus factor 2:** the reviewer of a slice must be able to take it over if the owner is unavailable.
- **Member 1 owns migrations:** nobody else adds a migration; you open an issue with the model change and Member 1 generates it. This avoids the classic five-people-five-migrations merge conflict.
- **Member 5 does not wait for real data:** the synthetic seed lets the AI stream run in parallel from Sprint 1.

---

## 3. Scope

### In scope

- The 3 aggregates (`MenuItem`, `DailyMenu`, `Order`), 9 business slices and the AI slice.
- Time rules driven by `TimeProvider` (order cutoff, pickup windows, no-show).
- The hard concurrency rule with `Version` and **409 Conflict**.
- Three console tools: **Seed** (synthetic history), **Train** (produces `demand-model.zip`), **Evaluate** (model vs baseline).
- Unit, handler and integration tests; a Postman collection covering happy paths and every rule violation.

### Out of scope (explicitly, to protect the deadline)

- Authentication/authorization. The student is identified by a `studentId` in the request; the manager/staff endpoints are not protected. This is documented as a known limitation.
- Payments, a front-end UI, notifications, allergens and nutrition data.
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
        +decimal Price
        +bool IsActive
        +Deactivate()
    }

    class DailyMenu {
        +Guid Id
        +DateOnly Date
        +Publish(entries, slots) Result
        +ReservePortions(menuItemId, qty) Result
        +ReleasePortions(menuItemId, qty)
        +BookSlot(start) Result
        +ReleaseSlot(start)
    }

    class DailyMenuEntry {
        +Guid MenuItemId
        +int PortionsTotal
        +int PortionsLeft
        +int Version
    }

    class PickupSlot {
        +TimeOnly Start
        +int Capacity
        +int Booked
        +int Version
    }

    class Order {
        +Guid Id
        +Guid StudentId
        +DateOnly MenuDate
        +TimeOnly PickupStart
        +OrderStatus Status
        +DateTime PlacedAtUtc
        +Cancel(nowUtc) Result
        +MarkPickedUp(nowUtc) Result
        +MarkNoShow(nowUtc) Result
    }

    class OrderLine {
        +Guid MenuItemId
        +int Quantity
    }

    class OrderStatus {
        <<enumeration>>
        Placed
        Cancelled
        PickedUp
        NoShow
    }

    DailyMenu "1" *-- "1..*" DailyMenuEntry : entries
    DailyMenu "1" *-- "1..*" PickupSlot : slots
    Order "1" *-- "1..*" OrderLine : lines
    Order --> OrderStatus
    DailyMenuEntry ..> MenuItem : MenuItemId
    OrderLine ..> MenuItem : MenuItemId
    Order ..> DailyMenu : MenuDate
```

**Aggregates and their boundaries**

| Aggregate | Root | Children | Invariants it protects |
|---|---|---|---|
| `MenuItem` | `MenuItem` | – | name unique, price > 0, an inactive item cannot be put on a new menu |
| `DailyMenu` | `DailyMenu` | `DailyMenuEntry`, `PickupSlot` | one menu per date, a dish appears once per menu, `PortionsLeft` in `[0, PortionsTotal]`, `Booked` in `[0, Capacity]` |
| `Order` | `Order` | `OrderLine` | at least one line, quantity ≥ 1, explicit state machine |

> **Conscious trade-off:** `PlaceOrder` changes two aggregates in one transaction (it creates an `Order` and reserves portions and a slot on `DailyMenu`). Strict DDD says one aggregate per transaction; we accept the Unit of Work spanning both because the stock rule must be atomic and SQLite gives us a cheap local transaction.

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
```

Any other transition (for example `PickedUp → Cancelled`, or `NoShow → PickedUp`) returns `Error.Conflict("Order.InvalidTransition")`. **It never throws.**

---

## 5. Business rules catalogue

Every rule has an ID. Test names, issues and PRs refer to these IDs (for example `PlaceOrder_R1_after_cutoff_returns_OrdersClosed`).

> The thresholds (10:00, 15 minutes, N = 20) are design proposals from the brief and from us, not fixed requirements. They live in `appsettings.json`, never as magic numbers in code.

| ID | Rule | Enforced in | Error → HTTP |
|---|---|---|---|
| **R1** | Orders for date *D* close at **10:00 local time** (Europe/Bucharest) on *D*. | `DailyMenu` / `PlaceOrder` | `Order.OrdersClosed` → 422 |
| **R2** | Cancelling is allowed only while the order is `Placed` and before the cutoff of R1. | `Order.Cancel` | `Order.CancelWindowClosed` → 422 |
| **R3** | Each **15-minute pickup window** accepts at most **N** orders (default N = 20). | `PickupSlot` (counter + `Version`) | `PickupSlot.Full` → 409 |
| **R4** | ⚠️ **HARD RULE:** portion stock can **never** go negative. | `DailyMenuEntry` + `Version` | `DailyMenu.SoldOut` → 409 |
| **R5** | Two concurrent writes on the same menu entry or slot: exactly one wins, the other gets **409**. | EF Core concurrency token | `Concurrency.Conflict` → 409 |
| **R6** | An order not collected is marked `NoShow`, and only **after its pickup window has ended**. | `Order.MarkNoShow` | `Order.TooEarlyForNoShow` → 422 |
| **R7** | `MarkPickedUp` is allowed only on the menu date and only for `Placed` orders. | `Order.MarkPickedUp` | `Order.InvalidTransition` → 409 |
| **R8** | Cancelling returns portions and the slot place; `NoShow` does **not** return portions (the food was cooked). | `CancelOrder` handler | – |
| **R9** | A menu can be published once per date, only for today or a future date, with stock > 0 for each dish and only active menu items. | `DailyMenu.Publish` | `DailyMenu.AlreadyPublished` → 409, validation → 400 |
| **R10** | The forecast is a **suggestion**: it never changes stock or menus. | `GetDemandForecast` is a query | – |

**Time rules are always computed from `TimeProvider`.** No `DateTime.Now`, `DateTime.UtcNow` or `DateTimeOffset.Now` anywhere in `src/` (CI fails if it finds one, see [§13](#13-how-we-work)). Instants are stored as UTC; the cutoff is evaluated in the configured time zone, which matters on DST days (25 Oct 2026 and 28 Mar 2027).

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

    subgraph API["CampusCanteen API"]
        UC1(["UC-01 Create menu item"])
        UC2(["UC-02 Publish daily menu"])
        UC3(["UC-03 View daily menu"])
        UC4(["UC-04 Place order"])
        UC5(["UC-05 Cancel order"])
        UC6(["UC-06 Mark order picked up"])
        UC7(["UC-07 Mark order no-show"])
        UC8(["UC-08 View my orders"])
        UC9(["UC-09 View daily report"])
        UC10(["UC-10 Get demand forecast"])
    end

    subgraph TOOLS["Console tools"]
        UC11(["UC-11 Seed synthetic history"])
        UC12(["UC-12 Train forecast model"])
        UC13(["UC-13 Evaluate model vs baseline"])
    end

    MGR --- UC1
    MGR --- UC2
    MGR --- UC9
    MGR --- UC10
    STU --- UC3
    STU --- UC4
    STU --- UC5
    STU --- UC8
    STF --- UC3
    STF --- UC6
    STF --- UC7
    CLK -.- UC4
    CLK -.- UC5
    CLK -.- UC7
    DEV --- UC11
    DEV --- UC12
    DEV --- UC13

    UC4 -.->|includes| UC3
    UC10 -.->|uses data of| UC9
    UC12 -.->|uses data of| UC9
    UC2 -.->|informed by| UC10
```

### 6.2 Use case summary

| ID | Use case | Primary actor | Slice | Rules | Owner |
|---|---|---|---|---|---|
| UC-01 | Create menu item | Manager | `CreateMenuItem` | – | Member 1 |
| UC-02 | Publish daily menu (dishes, portions, pickup slots) | Manager | `PublishDailyMenu` | R9 | Member 2 |
| UC-03 | View daily menu with portions left and free slots | Student, staff | `GetDailyMenu` | – | Member 2 |
| UC-04 | Place order | Student | `PlaceOrder` | R1, R3, R4, R5 | Member 3 |
| UC-05 | Cancel order | Student | `CancelOrder` | R2, R5, R8 | Member 3 |
| UC-06 | Mark order picked up | Counter staff | `MarkPickedUp` | R7 | Member 4 |
| UC-07 | Mark order no-show | Counter staff | `MarkNoShow` | R6, R8 | Member 4 |
| UC-08 | View my orders | Student | `GetMyOrders` | – | Member 1 |
| UC-09 | View daily report (portions per dish, no entity loading) | Manager | `GetDailyReport` | – | Member 4 |
| UC-10 | Get demand forecast for the next working days | Manager / cook | `GetDemandForecast` | R10 | Member 5 |
| UC-11..13 | Seed, Train, Evaluate | ML maintainer | console tools | – | Member 5 |

### 6.3 Detailed use case: UC-04 Place order (the critical one)

| | |
|---|---|
| **Actor** | Student |
| **Preconditions** | A menu is published for the date; the student knows its dishes and slots (UC-03). |
| **Trigger** | `POST /api/orders` with `studentId`, `menuDate`, `pickupStart`, `lines[]`. |
| **Main success scenario** | 1. Validate the command (≥ 1 line, quantity ≥ 1, no duplicate dish). 2. Read `now` from `TimeProvider`; check R1. 3. Load the `DailyMenu` for the date. 4. Reserve portions for every line (R4) and book the pickup slot (R3); each touched entry/slot bumps its `Version`. 5. Create the `Order` in status `Placed`. 6. Unit of Work commits once. 7. Return **201 Created** with the order id and `Location` header. |
| **A1 Menu not published** | 404 `DailyMenu.NotFound`. |
| **A2 After 10:00** | 422 `Order.OrdersClosed`. Nothing is written. |
| **A3 Not enough portions** | 409 `DailyMenu.SoldOut` with the dish id. Nothing is written. |
| **A4 Slot full** | 409 `PickupSlot.Full`. Nothing is written. |
| **A5 Concurrent conflict** | Another request changed the same entry or slot between read and write: the handler retries **once** from step 2 (decision D1); if it conflicts again → 409 `Concurrency.Conflict`. |
| **Postconditions** | `PortionsLeft` decreased by exactly the ordered quantity and is ≥ 0; slot `Booked` ≤ `Capacity`. |

**Acceptance criteria (Given / When / Then), as they will appear in the issue:**

- *Given* a dish with `PortionsLeft = 1` *when* two students order it at the same moment *then* exactly one gets 201, the other gets 409, and `PortionsLeft = 0`.
- *Given* the clock shows 09:59:59 local *when* a student orders *then* 201; *given* 10:00:00 *then* 422 `Order.OrdersClosed`.
- *Given* a slot with `Booked = Capacity` *when* a student picks that slot *then* 409 `PickupSlot.Full`.

---

## 7. API surface

Proposed routes. The forecast route is the one from the brief.

| # | Slice | Method & route | Type | Success | Owner |
|---|---|---|---|---|---|
| 1 | CreateMenuItem | `POST /api/menu-items` | Command | 201 | M1 |
| 2 | PublishDailyMenu | `POST /api/daily-menus` | Command | 201 | M2 |
| 3 | GetDailyMenu | `GET /api/daily-menus/{date}` | Query | 200 | M2 |
| 4 | PlaceOrder | `POST /api/orders` | Command | 201 | M3 |
| 5 | CancelOrder | `POST /api/orders/{id}/cancel` | Command | 204 | M3 |
| 6 | MarkPickedUp | `POST /api/orders/{id}/pickup` | Command | 204 | M4 |
| 7 | MarkNoShow | `POST /api/orders/{id}/no-show` | Command | 204 | M4 |
| 8 | GetMyOrders | `GET /api/students/{studentId}/orders?from=&to=&page=` | Query | 200 | M1 |
| 9 | GetDailyReport | `GET /api/reports/daily?date=` | Query (projection) | 200 | M4 |
| 10 | GetDemandForecast | `GET /api/menu/forecast?days=5` | Query (AI) | 200 | M5 |

### Error → HTTP mapping (one place, in the API layer)

| `ErrorType` | HTTP | Examples |
|---|---|---|
| `Validation` | 400 | empty lines, quantity ≤ 0, `days` outside 1..10 |
| `NotFound` | 404 | no menu for that date, unknown order id |
| `Conflict` | 409 | `Concurrency.Conflict`, `DailyMenu.SoldOut`, `PickupSlot.Full`, `Order.InvalidTransition`, `DailyMenu.AlreadyPublished` |
| `BusinessRule` | 422 | `Order.OrdersClosed`, `Order.CancelWindowClosed`, `Order.TooEarlyForNoShow` |

All errors are returned as RFC 9457 `ProblemDetails` with the error `code` in an extension field, so Postman tests can assert on the code and not only on the status.

---

## 8. Architecture

### 8.1 Request flow (every slice looks like this)

```mermaid
flowchart LR
    C["Client / Postman"] --> E["Endpoint<br/>routing + binding, no logic"]
    E --> H["Command / Query handler<br/>hand-written CQRS"]
    H --> D["Domain aggregate<br/>rules return Result"]
    H --> R["Repository"]
    H --> U["Unit of Work"]
    H --> T["TimeProvider"]
    R --> DB[("SQLite<br/>EF Core")]
    U --> DB
    H --> M["Result to HTTP mapping<br/>ProblemDetails"]
    M --> C
```

- **Commands** go through repositories and the Unit of Work and load aggregates.
- **Queries** (`GetDailyMenu`, `GetMyOrders`, `GetDailyReport`) read with `AsNoTracking()` and `Select` straight into DTOs; `GetDailyReport` never materialises entities.
- No MediatR: handlers implement our own `ICommandHandler<TCommand, TResult>` / `IQueryHandler<TQuery, TResult>` and are registered explicitly.

### 8.2 Solution layout

```text
campus-canteen/
├── src/
│   ├── CampusCanteen.Api/              # minimal API host, DI, appsettings, error mapping
│   │   └── Features/                   # one folder per vertical slice
│   │       ├── MenuItems/CreateMenuItem/      # Endpoint.cs, Command.cs, Handler.cs, Validator.cs
│   │       ├── DailyMenus/PublishDailyMenu/
│   │       ├── DailyMenus/GetDailyMenu/
│   │       ├── Orders/PlaceOrder/
│   │       ├── Orders/CancelOrder/
│   │       ├── Orders/MarkPickedUp/
│   │       ├── Orders/MarkNoShow/
│   │       ├── Orders/GetMyOrders/
│   │       ├── Reports/GetDailyReport/
│   │       └── Forecast/GetDemandForecast/
│   ├── CampusCanteen.Domain/           # aggregates, value objects, Result<T>, Error, domain errors
│   ├── CampusCanteen.Infrastructure/   # DbContext, configurations, migrations, repositories, UoW
│   └── CampusCanteen.Forecasting/      # IDemandForecaster, ML.NET forecaster, baseline, series query, ML schema
├── tools/
│   ├── CampusCanteen.Seed/             # generates SYNTHETIC weeks of orders
│   ├── CampusCanteen.Train/            # trains SSA, writes models/demand-model.zip
│   └── CampusCanteen.Evaluate/         # rolling backtest: model MAE vs baseline MAE
├── tests/
│   ├── CampusCanteen.Domain.Tests/         # pure unit tests on aggregates
│   ├── CampusCanteen.Handlers.Tests/       # handlers with hand-written fakes
│   ├── CampusCanteen.IntegrationTests/     # WebApplicationFactory + real SQLite file
│   └── CampusCanteen.Forecasting.Tests/    # fake forecaster, baseline, calendar
├── postman/                            # collection + environment
├── data/synthetic/                     # generated CSVs, every file marked SYNTHETIC
├── models/                             # demand-model.zip (see decision D9)
├── docs/adr/                           # architecture decision records
└── .github/workflows/ci.yml
```

`CampusCanteen.Forecasting` is a separate project on purpose: the API, Train and Evaluate all reference it, so **the input/output schema of the model is defined once** and the three can never disagree.

### 8.3 AI as a swappable port

```mermaid
flowchart LR
    EP["GET /api/menu/forecast"] --> H["GetDemandForecast handler"]
    H --> P{{"IDemandForecaster"}}
    P --> ML["MlNetDemandForecaster<br/>loads demand-model.zip"]
    P --> FK["FakeDemandForecaster<br/>deterministic, for tests"]
    P --> BL["SeasonalNaiveForecaster<br/>same weekday last week"]
    H -.->|model missing or fails| BL
```

The implementation is chosen from `appsettings.json` (`Ai:Provider = MlNet | Baseline | Fake`). If the model file is missing or throws, the handler falls back to the baseline and says so in the response (`"mode": "baseline"`).

---

## 9. The hard rule: stock never goes negative

### 9.1 What happens when two students want the last portion

```mermaid
sequenceDiagram
    autonumber
    actor A as Student A
    actor B as Student B
    participant API as PlaceOrder handler
    participant DB as SQLite

    A->>API: POST /api/orders (last portion of soup)
    B->>API: POST /api/orders (same dish)
    API->>DB: read entry for A (PortionsLeft 1, Version 7)
    API->>DB: read entry for B (PortionsLeft 1, Version 7)
    API->>DB: A - UPDATE set PortionsLeft 0, Version 8 WHERE Version = 7
    DB-->>API: 1 row affected, commit
    API-->>A: 201 Created
    API->>DB: B - UPDATE set PortionsLeft 0, Version 8 WHERE Version = 7
    DB-->>API: 0 rows affected (DbUpdateConcurrencyException)
    Note over API: retry once - re-read, PortionsLeft is 0
    API-->>B: 409 Conflict (DailyMenu.SoldOut)
```

### 9.2 Design notes for SQLite

- SQLite has **no server-generated `rowversion`**, so `Version` is an `int` that the **domain increments** whenever it changes stock or a slot, and EF Core treats it as a concurrency token (`.IsConcurrencyToken()`). EF Core then adds `AND Version = @original` to the `UPDATE`; 0 rows affected → `DbUpdateConcurrencyException`.
- The Unit of Work catches `DbUpdateConcurrencyException` and turns it into `Result.Failure(Errors.Concurrency.Conflict)`. **Exceptions do not escape the handler for expected errors.**
- The `Version` lives on each `DailyMenuEntry` (per dish) and each `PickupSlot`, not on the whole menu, so orders for different dishes do not block each other unnecessarily.
- R3 (window capacity) is enforced with the same mechanism: a `Booked` counter with a `Version`, not a `COUNT(*)` query. A count query has a race window and can overshoot by one under load.
- SQLite serialises writers; parallel integration tests can see "database is locked". We enable WAL mode and keep a busy timeout; the deterministic two-`DbContext` test (see §11) does not depend on timing.

### 9.3 How we prove it

1. **Deterministic test:** two `DbContext` instances load the same entry, the first saves, the second must fail with a conflict and `PortionsLeft` must be 0.
2. **Load test:** stock = *k*, fire *n > k* parallel `POST /api/orders` through `WebApplicationFactory` → exactly *k* × 201, *n − k* × 409, final `PortionsLeft = 0`, never negative. Repeated 20 times in CI.
3. **Postman demo:** a Postman runner script with two parallel requests, used in the final presentation.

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
    DB --> Q["Daily series query<br/>shared with GetDailyReport"]
    Q --> TR["Train tool<br/>ForecastBySsa"]
    TR --> MZ[["models/demand-model.zip"]]
    Q --> EV["Evaluate tool<br/>rolling backtest"]
    MZ --> EV
    EV --> RP["MAE: model vs baseline<br/>written to README"]
    MZ --> API["API startup<br/>loads the model"]
    API --> F["GET /api/menu/forecast?days=5"]
```

### 10.3 Data

- **Series definition (decision D6):** one value per **working day** = total portions in orders for that date with status `Placed`, `PickedUp` or `NoShow` (cancelled orders are excluded; no-shows count because the food was cooked).
- **Target (decision D5):** we forecast the **total** first. Per-dish forecasting is a stretch goal: menus change every day, so a dish's series has gaps on the days it is not served, and SSA needs a continuous series.
- **Working days only:** weekends and public holidays are not part of the series, so the weekly pattern has period **5**, not 7. A `WorkingDayCalendar` (configurable holiday list, owned by Member 2) maps forecast steps 1..5 to real dates.
- **Synthetic data first:** the Seed tool generates ~26 weeks with weekday seasonality (for example Monday high, Friday low), a slow trend, noise, holiday gaps and an exam-period dip, using a fixed random seed. Every generated file and every README number based on it is marked **SYNTHETIC**.

### 10.4 Model

`ForecastBySsa` from `Microsoft.ML.TimeSeries`. Its key parameters are `windowSize` (L, the trajectory-matrix window), `seriesLength` (N, the buffer kept for modelling), `trainSize` (how much of the series is used for training) and `horizon` (values to forecast), plus `confidenceLevel` (default 0.95) with lower/upper bound columns for the interval.

Starting point:

| Parameter | Start value | Why |
|---|---|---|
| `windowSize` | 5 or 10 | one or two working weeks, matches the weekly period |
| `seriesLength` | 20–30 | four to six working weeks in the buffer |
| `trainSize` | full history | must be comfortably larger than `windowSize` (we believe ML.NET requires more than 2 × `windowSize`) |
| `horizon` | 5 | the brief asks for the next 5 working days |
| `confidenceLevel` | 0.95 | interval returned to the manager |

### 10.5 Response

```json
{
  "mode": "ml",
  "modelVersion": "2026-12-05-synthetic",
  "generatedAtUtc": "2026-12-07T08:12:00Z",
  "days": [
    { "date": "2026-12-08", "portions": 412, "lower": 371, "upper": 455 },
    { "date": "2026-12-09", "portions": 398, "lower": 352, "upper": 447 }
  ],
  "note": "Suggestion only. Stock is never changed automatically."
}
```

`mode` is `"ml"` or `"baseline"`. Portions are rounded **up**; the lower bound is **clipped at 0** (SSA intervals can go negative).

### 10.6 Evaluation (not a unit test)

- **Baseline:** seasonal naive, "the same weekday last week".
- **Method:** rolling-origin backtest over the last 6 weeks: train on everything before Monday, forecast Monday–Friday, compare with actuals; repeat for each week.
- **Metric:** MAE (portions/day), also reported per weekday.
- **Acceptance:** the ML model is used only if its MAE is lower than the baseline's on the held-out weeks. If it is not, the API serves the baseline and we document why. **That is a valid result, and the lesson.**

| Run | Data | Model MAE | Baseline MAE | Winner | Notes |
|---|---|---|---|---|---|
| _to be filled_ | SYNTHETIC, 26 weeks | – | – | – | – |

### 10.7 Pitfalls we have already identified

| Pitfall | What we do about it |
|---|---|
| Synthetic data teaches the model the rule that generated it | Say it explicitly in the results; also evaluate on a seed with a regime change (exam weeks) the generator did not use for training |
| Censored demand: when a dish sells out, "sold" < "wanted" | Flag sold-out days in the series; discuss in the README; stretch goal: count rejected `SoldOut` attempts |
| Calendar days vs working days | Series contains working days only; calendar maps steps to dates |
| Holidays and semester breaks break the pattern | Holiday list in config; exam/break weeks marked in the synthetic data |
| Negative or fractional forecasts | Clip at 0, round up |
| Stale model | `modelVersion` in the response; Train tool re-run before the demo; retraining is a documented manual step |
| The time-series engine is stateful | Load the `ITransformer` once at startup; create the prediction engine per request (or guard it) and never call it with new observations in the API |

---

## 11. Testing strategy

```mermaid
flowchart TB
    P["Postman + Newman<br/>~40 requests, happy paths and every rule violation"]
    I["Integration tests<br/>WebApplicationFactory + real SQLite file<br/>concurrency, migrations, HTTP mapping"]
    H["Handler tests<br/>hand-written fakes: repositories, UoW, TestClock, forecaster"]
    D["Domain unit tests<br/>aggregates, state machine, time rules"]
    P --- I
    I --- H
    H --- D
```

**Hand-written fakes** (no mocking library):

- `TestClock : TimeProvider`: settable UTC now, configurable local time zone, `Advance(TimeSpan)`.
- `InMemoryDailyMenuRepository`, `InMemoryOrderRepository`, `FakeUnitOfWork` (can be told to simulate a concurrency conflict on the next commit).
- `FakeDemandForecaster`: a fixed formula (for example `100 + 10 × weekday`) so forecast endpoint tests are deterministic and never touch ML.NET.

### Rule → test traceability

| Rule | Domain unit | Handler (fakes) | Integration | Postman |
|---|---|---|---|---|
| R1 cutoff 10:00 | 09:59:59 ok, 10:00:00 rejected, DST day | ✅ | – | ✅ |
| R2 cancel window | ✅ | ✅ | – | ✅ |
| R3 slot capacity | ✅ | ✅ | parallel bookings on last place | ✅ |
| **R4 stock ≥ 0** | ✅ | ✅ | **deterministic + load test** | ✅ |
| **R5 409 on conflict** | – | simulated conflict + retry | **two `DbContext` test** | ✅ |
| R6 no-show timing | ✅ | ✅ | – | ✅ |
| R7 pickup | ✅ | ✅ | – | ✅ |
| R8 restock on cancel only | ✅ | ✅ | ✅ | ✅ |
| R9 publish rules | ✅ | ✅ | – | ✅ |
| R10 forecast is read-only | – | stock unchanged after call | ✅ | ✅ |

Test names follow `Method_Rule_Condition_Expected`, for example `PlaceOrder_R4_two_buyers_last_portion_one_gets_409`.

---

## 12. Project plan and timeline

**Assumptions**:

> To be done.

### 12.1 Timeline

> To be done.

### 12.2 Milestones

| Milestone | Date | Done when |
|---|---|---|
| **M0** Foundations ready | - | Empty solution builds in CI; conventions, DoD and ADR-001..003 merged; both spikes answered |
| **M1** Menu side | - | Create items, publish a menu, read it with stock and slots; domain tests for all rules green |
| **M2** Hard rule | - | `PlaceOrder`/`CancelOrder` merged; deterministic and load concurrency tests green in CI |
| **M3** All slices | - | 10 slices merged behind tests; forecast endpoint answers (ML or baseline) |
| **M4** Feature freeze | - | Evaluation table filled; Postman suite green in CI; tag `v0.9.0` |
| **M5** Release | - | Tag `v1.0.0`; README complete; demo rehearsed twice |

### 12.3 Sprint-by-sprint plan

> To be completed.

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
    CI -- yes --> RV{"1 approval<br/>from reviewer"}
    RV -- changes --> C
    RV -- approved --> M["Squash merge<br/>to main"]
    M --> D["Issue Done"]
```

- **Board:** GitHub Projects with columns *Backlog → Ready → In progress → In review → Done*; one milestone per sprint; labels `slice`, `ai`, `infra`, `test`, `bug`, `docs`, `buffer`, `rule:R1`…`rule:R10`.
- **Branches:** short-lived, from `main`: `feat/<slice>`, `fix/<issue>`, `test/<topic>`, `docs/<topic>`. Rebase on `main` before asking for review.
- **Commits:** Conventional Commits (`feat(place-order): reserve portions with version check`).
- **`main` is protected:** PR only, CI green, 1 approval, squash merge, no force-push.
- **PR size:** aim for < 400 changed lines; a slice can be split into domain → handler → endpoint PRs.

### Definition of Ready (an issue can be started when…)

- the slice name, route and rule IDs are written down;
- acceptance criteria are written as Given / When / Then;
- it has an owner, a reviewer and a sprint milestone.

### Definition of Done (a slice is done when…)

- [ ] endpoint, command/query, handler and validator exist in its `Features/` folder;
- [ ] expected errors return `Result` failures, **no exceptions for business rules**;
- [ ] every clock-dependent decision uses `TimeProvider`;
- [ ] domain unit tests and handler tests with fakes cover every rule the slice touches;
- [ ] Postman requests exist for the happy path and for every error code of the slice;
- [ ] CI is green (build, tests, forbidden-API check, Newman);
- [ ] reviewed and approved by the assigned reviewer;
- [ ] README / ADR updated if behaviour or a rule changed.

### CI pipeline (`.github/workflows/ci.yml`)

1. `actions/setup-dotnet` with `10.0.x`
2. `dotnet restore` → `dotnet build -c Release` (warnings as errors)
3. `dotnet test` (unit + handler + integration) with coverage report
4. **Forbidden-API check:** fail if `DateTime.Now`, `DateTime.UtcNow` or `DateTimeOffset.Now` appears under `src/`
5. Start the API on a temporary SQLite file and run the Postman collection with Newman (from Sprint 4)

### Meetings

| Meeting | When | Length | Purpose |
|---|---|---|---|
| Sprint planning | first Monday of the sprint | 45 min | pick issues, check capacity, assign reviewers |
| Async stand-up | every weekday, chat thread | 2 min each | done / next / blocked |
| Mid-sprint sync | Thursday of week 1 | 20 min | unblock, re-plan if needed |
| Review + retro | last Friday of the sprint | 45 min | demo to each other, one thing to keep, one to change |

Decisions are recorded as ADRs in `docs/adr/` (`NNN-title.md`: context, decision, consequences). If it isn't in an ADR or this README, it wasn't decided.

---

## 14. Risks

| # | Risk | Likelihood | Impact | Mitigation | Owner |
|---|---|---|---|---|---|
| 1 | ML.NET packages do not work as expected on net10.0 | Low | High | Sprint 0 spike; pin a working version; worst case the API ships with the baseline forecaster | M5 |
| 2 | SSA does not beat the baseline | Medium | Low | That is an accepted outcome: document it, serve the baseline, explain why | M5 |
| 3 | Concurrency tests are flaky on SQLite | Medium | High | Deterministic two-context test as the main proof; WAL + busy timeout; run load test 20× | M3 |
| 4 | Time-zone / DST bugs around the 10:00 cutoff | Medium | Medium | `TestClock` with a configurable zone; explicit DST tests; UTC storage | M2, M3 |
| 5 | Migration merge conflicts | High | Medium | Single migrations owner (M1); model changes requested through issues | M1 |
| 6 | A member is unavailable (exams, illness) | Medium | High | Reviewer is the backup owner; small PRs; nothing lives only on a laptop | All |
| 7 | Scope creep (auth, UI, payments) | Medium | Medium | §3 "Out of scope" is binding; new ideas go to a `later` label | M1 |
| 8 | EF Core SQLite limitations (e.g. `DateTimeOffset` or `decimal` comparisons and aggregates in queries) | Medium | Medium | Store UTC `DateTime`; report on integer portions; check the EF Core SQLite limitations page in Sprint 1 | M1, M4 |
| 9 | End-of-semester crunch | High | High | Feature freeze on 20 Dec; winter break is buffer, not plan | All |

---

## 15. Open decisions

To be closed (and recorded as ADRs) by the sprint shown. The recommendation is the default if nobody objects.

| ID | Question | Recommendation |
|---|---|---|
| D1 | Retry automatically on a `Version` conflict? | Yes, **once**, then 409 |
| D2 | How to enforce slot capacity (R3)? | `PickupSlot` counter with `Version` (not a count query) |
| D3 | Pickup hours and N per window | 12:00–15:00, N = 20 (config) |
| D4 | Limit of one order per student per day? | Yes (simple, prevents hoarding); config flag |
| D5 | Forecast target: total or per dish? | Total first; per dish only as a stretch |
| D6 | What counts as demand in the series? | `Placed` + `PickedUp` + `NoShow` |
| D7 | HTTP code for "orders closed" | 422 (rule), keep 409 for conflicts |
| D8 | Does `NoShow` return portions? | No |
| D9 | Commit `demand-model.zip` or build it in CI? | Commit the small model trained on synthetic data, with its data hash and parameters in `models/README.md` |
| D10 | Student identity without authentication | `studentId` in the route/body; documented limitation |

---

## 16. Verify before building

The project brief says plainly that nothing was compiled or checked. Status of each item:

| Item | Status |
|---|---|
| ML.NET packages on net10.0 | `Microsoft.ML` and `Microsoft.ML.TimeSeries` **5.0.0** were released in Nov 2025 and target .NET Standard 2.0, so they should run on net10.0. |
| `ForecastBySsa` parameters | Signature confirmed in the API docs (`windowSize`, `seriesLength`, `trainSize`, `horizon`, `confidenceLevel` with bound columns). The exact minimum history relative to `windowSize` is **not yet confirmed**. |
| SQLite optimistic concurrency with an app-managed `Version` | Standard EF Core pattern. |
| `Europe/Bucharest` time-zone id on Windows, Linux and the CI runner | Check. |
| EF Core SQLite query limitations | Check the provider limitations page. |
| Thresholds (10:00, 15 min, N = 20) | Proposals; live in configuration. |
| Training data | None exists yet: everything starts **synthetic** and is labelled so. |

---

## 17. Getting started

> Commands are the planned interface; they become real as the projects land.

**Prerequisites:** .NET 10 SDK, Git, Postman (or `npm i -g newman`).

```bash
git clone https://github.com/<org>/campus-canteen.git
cd campus-canteen

dotnet build
dotnet test

# 1. generate SYNTHETIC history (26 working weeks, fixed seed)
dotnet run --project tools/CampusCanteen.Seed -- --weeks 26 --seed 42

# 2. train the SSA model -> models/demand-model.zip
dotnet run --project tools/CampusCanteen.Train

# 3. compare the model with the baseline
dotnet run --project tools/CampusCanteen.Evaluate -- --weeks 6

# 4. run the API
dotnet run --project src/CampusCanteen.Api
```

**Configuration** (`src/CampusCanteen.Api/appsettings.json`):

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
    "OneOrderPerStudentPerDay": true,
    "Holidays": [ "2026-11-30", "2026-12-01", "2026-12-25", "2026-12-26", "2027-01-01", "2027-01-02" ]
  },
  "Ai": {
    "Provider": "MlNet",
    "ModelPath": "models/demand-model.zip"
  }
}
```

**Postman:** import `postman/CampusCanteen.postman_collection.json` and `postman/local.postman_environment.json`, then run the collection in order (it seeds its own menu items).

---

## 18. Final deliverables checklist

- [ ] 10 slices (9 business + `GetDemandForecast`) merged, each meeting the Definition of Done
- [ ] Hard rule proven: deterministic test, load test and a live Postman demo
- [ ] Domain, handler and integration tests green in CI
- [ ] Postman collection with happy paths and every error code, run by Newman in CI
- [ ] Seed, Train and Evaluate tools working from a clean clone
- [ ] Evaluation table in §10.6 filled in, with an honest comparison against the baseline and the data marked SYNTHETIC
- [ ] ADRs for every decision in §15
- [ ] `v1.0.0` tag and release notes
- [ ] Demo rehearsed; every member presents their own slices

---

<sub>Project brief: "5 new projects with an AI module" (F. Olariu, Oct 2026). Rules and thresholds are design proposals and can be changed by the team; every change is recorded as an ADR.</sub>
