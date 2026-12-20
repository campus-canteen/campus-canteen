*[CampusCanteen](../../README.md) · README §4 · [all chapters](../../README.md#chapters)*

# 4. Domain model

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

## Relationships (Sprint 1 requirement)

| Kind | Where |
| --- | --- |
| **One-to-many** | `DailyMenu` → `PickupSlot`; `Order` → `OrderLine`; `Order` → `DishRating` (by the order's id, a separate aggregate, D65); `Wallet` → `WalletEntry` (D66) |
| **Many-to-many through a join entity** | `DailyMenu` ↔ `MenuItem` through **`DailyMenuEntry`** (a menu has many dishes, a dish is on many menus; the join entity carries the portion stock). `Order` ↔ `MenuItem` through `OrderLine` works the same way. |
| **Value objects** (immutable `record`) | `Price` (amount > 0), `PickupWindow` (start < end) |

Modelling rules, from Sprint 1: every entity has a `Guid Id`, created by its own factory with `Guid.CreateVersion7()` (time-ordered; no id is accepted from outside the domain, D21); value objects are `record`s; state is validated inside factory methods and methods, which return a `Result` instead of throwing; setters are `private set`; collections are exposed only as `IReadOnlyList<T>`; the domain does not reference ASP.NET or EF Core.

Child entities (`DailyMenuEntry`, `PickupSlot`, `OrderLine`) have no public constructor: the root creates them from plain input records (`NewMenuEntry`, `NewPickupSlot`, `NewOrderLine`), so an invalid child can never exist. `DailyMenu.Update` is all-or-nothing and keeps the id and reservations of every dish and slot that stays on the menu. Methods stay at a cyclomatic complexity of 10 or less (D22): creating the children goes through one helper, `ResultList.CreateAll`, and `Update` is split into small steps (validate, plan entries, plan slots, apply).

Domain methods never read configuration or the clock. The handler builds the instants it needs (`cutoffUtc`, `pickupEndUtc`, `todayLocal`) from `appsettings.json` and `TimeProvider` and passes them in. The concurrency token (`Version`) is **not part of the domain** at all; EF Core manages it (see [§9.2](09-the-hard-rule.md#92-design-notes-for-sqlite)).

## Aggregates and their boundaries

| Aggregate | Root | Children | Invariants it protects |
| --- | --- | --- | --- |
| `MenuItem` | `MenuItem` | – (`Price` value object, `Allergens` flags) | name required, price > 0 (R12), description at most 300 characters (R21), allergens only from the EU's 14 (R22) |
| `DailyMenu` | `DailyMenu` | `DailyMenuEntry`, `PickupSlot` | one menu per date, a dish appears once per menu, `PortionsLeft` in `[0, PortionsTotal]`, `Booked` in `[0, Capacity]` |
| `Order` | `Order` | `OrderLine` | at least one line, quantity ≥ 1, explicit state machine; each line keeps its price, the payment method never changes (R32) |
| `Wallet` | `Wallet` | `WalletEntry` | one per student; entries only added; the balance is their sum and never below zero; a refund never more than the order's charge; a reference never used twice (R33, D66) |
| `DishRating` | `DishRating` | – | one per order and dish, only on a picked-up order of its student, only within 7 days of its day (R31, D65); it refers to its order by id and never changes it |
| `FavouriteDish` | `FavouriteDish` | – | one per student and dish (R43); it refers to the student and the dish by id; a dish of any state may be starred; it holds nothing and changes nothing else |
| `AccountSession` | `AccountSession` | – | one per sign-in of an account (R44, D78); it refers to the account by id; its device at most 100 characters; ended after 14 days without activity, its activity recorded at most once an hour; it changes nothing else |
| `AuditEntry` | `AuditEntry` | – | one per staff action (R45, D78), written in the action's own save and never changed or deleted; it refers to the staff account and to what was acted on by id, with no foreign key, so it outlives a deleted account; a dish's name or a menu's date is copied as its label (at most 200 characters); it holds only its action's values (an amount, the old price, a role, a state) |

Cross-aggregate rules (unique menu-item name, "a dish on a menu must exist and be active", "an item on a menu cannot be deleted", the cutoff lock) need data from more than one aggregate or the clock, so they are checked in the **handler**, never in the endpoint.

> **Conscious trade-off:** `PlaceOrder` changes two aggregates in one transaction (it creates an `Order` and reserves portions and a slot on `DailyMenu`; since D66 a `Wallet` order also charges the `Wallet`, a third). Strict DDD says one aggregate per transaction; we accept the Unit of Work spanning both because the stock rule must be atomic and SQLite gives us a cheap local transaction.

## Order state machine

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
