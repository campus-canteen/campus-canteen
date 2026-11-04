# PlaceOrder: a guide for the team

How a student's order is placed (Sprint 3): the request, the checks in their order, the files involved and how it is tested. The rules themselves live in README §5; this guide only explains how `PlaceOrder` applies them.

## 1. What it does

A student orders dishes from a published menu and picks a pickup slot. If every check passes, the API creates the order, takes the portions off the menu's stock and books a place in the slot, all saved once through the unit of work.

## 2. The endpoint

```http
POST /api/v1/orders
Content-Type: application/json
```

```json
{
  "studentId": "11111111-1111-1111-1111-111111111111",
  "menuDate": "2026-11-02",
  "pickupStart": "12:00:00",
  "lines": [
    { "menuItemId": "22222222-2222-2222-2222-222222222222", "quantity": 1 }
  ]
}
```

`pickupStart` names the slot by its start time.

**Success:** `201 Created` with the order in the body. There is **no `Location` header**: the brief has no endpoint that reads one order back (D24); a student's orders will be listed by `GetMyOrders`.

```json
{
  "id": "…",
  "studentId": "11111111-1111-1111-1111-111111111111",
  "menuDate": "2026-11-02",
  "pickupStart": "12:00:00",
  "lines": [
    { "menuItemId": "22222222-2222-2222-2222-222222222222", "quantity": 1 }
  ]
}
```

## 3. The checks, in order (UC-04)

The first check that fails decides the answer, and nothing is saved.

| # | Check | Code | HTTP |
| --- | --- | --- | --- |
| 1 | The request itself: a student, a date, at least one line, quantity ≥ 1, each dish once (`Order.CanPlace`) | `Order.StudentRequired`, `Order.MenuDateRequired`, `Order.EmptyLines`, `Order.InvalidQuantity`, `Order.MenuItemRequired`, `Order.DuplicateLine` | 400 |
| 2 | The 10:00 cutoff of the menu date has not passed (R1) | `Order.OrdersClosed` | 422 |
| 3 | A menu is published for the date | `DailyMenu.NotFound` | 404 |
| 4 | The student has no active order that day (R11) | `Order.AlreadyExists` | 409 |
| 5 | Every dish exists and is active | `DailyMenu.UnknownMenuItem`, `MenuItem.Inactive` | 422 |
| 6 | The menu reserves the portions: each dish is on the menu and has enough left (R4) | `DailyMenu.ItemNotOnMenu` (422), `DailyMenu.SoldOut` (409) | 422 / 409 |
| 7 | The menu books the slot: it exists and has room (R3) | `PickupSlot.NotFound` (422), `PickupSlot.Full` (409) | 422 / 409 |
| 8 | The unit of work saves once; a lost race is retried once (R5, D1) | `Concurrency.Conflict` | 409 |

Checking the request first means a malformed request is always a 400, whatever the menu looks like.

**The retry.** Two requests can read the same stock or slot at once. The `Version` tokens (D14) let only one save win; the other gets `Concurrency.Conflict`. `PlaceOrder` then resets the tracked state (`IUnitOfWork.Reset()`), reads everything again and runs once more from step 2. If the second attempt also loses, the answer is `409 Concurrency.Conflict`. The same retry turns a race between two orders of one student into `Order.AlreadyExists`, because the unique index makes the second save fail and the retry finds the first order.

## 4. Files

| Area | File |
| --- | --- |
| Route and HTTP mapping | `src/CampusCanteen.Api/Features/Orders/PlaceOrder/PlaceOrderEndpoint.cs` |
| Request, command, response | `PlaceOrderRequest.cs`, `PlaceOrderCommand.cs`, `PlaceOrderResponse.cs` in the same folder |
| Handler | `src/CampusCanteen.Api/Features/Orders/PlaceOrder/PlaceOrderHandler.cs` |
| Domain | `src/CampusCanteen.Domain/Orders/Order.cs` (`CanPlace`, `Place`), `DailyMenu.ReservePortions` / `BookSlot` |
| Repository | `src/CampusCanteen.Domain/Orders/IOrderRepository.cs`, `src/CampusCanteen.Infrastructure/Persistence/Repositories/EfOrderRepository.cs` |
| EF Core mapping | `src/CampusCanteen.Infrastructure/Persistence/Configurations/OrderConfiguration.cs`, `OrderLineConfiguration.cs` |
| DI and routes | `src/CampusCanteen.Api/Features/Orders/OrdersHandlers.cs`, `OrdersEndpoints.cs` |

The endpoint only maps the request and the result; the handler orchestrates; `Order` and `DailyMenu` change their own state.

## 5. Persistence

Two tables, `Orders` and `OrderLines` (one order, many lines, lines deleted with their order). R11 is also enforced by a filtered unique index:

```text
(StudentId, MenuDate) WHERE Status <> Cancelled
```

The handler checks R11 first for a clear `Order.AlreadyExists`; the index stops two concurrent requests. `OrderStatus` is stored as a number, so its values are fixed in the enum and never renumbered.

The schema is created with `EnsureCreated` (D23), which never changes an existing database: **delete your local `canteen.db`** after pulling a schema change. Migrations come later and are M1's.

## 6. Tests

- Handler tests: `tests/CampusCanteen.Api.Tests/Features/Orders/PlaceOrder/`, one per check in §3, including both retry outcomes.
- Integration tests (real HTTP, in-memory SQLite): `tests/CampusCanteen.Api.IntegrationTests/Features/Orders/PlaceOrder/`, including R11 through the API and the unique index on its own.
- Postman: the `Orders` folder runs on its own or after the others, with a request for every check in §3 (three of the 400 codes) except the lost race, which needs parallel requests (the load test, README §9.3).

```powershell
dotnet test --filter "FullyQualifiedName~Orders"
```

## 7. The rest of the lifecycle

- `POST /api/v1/orders/{id}/cancel`: a `Placed` order, before the cutoff (R2); gives the portions and the slot place back (R8).
- `POST /api/v1/orders/{id}/pickup`: a `Placed` order, on its menu date (R7).
- `POST /api/v1/orders/{id}/no-show`: a `Placed` order, after its pickup window ended (R6); keeps the portions and the slot place, because the food was cooked (R8).

`GetMyOrders`, the daily report, the forecast and the load test are later sprints.
