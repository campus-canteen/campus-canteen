# ADR-060: The student's cart kept in the database

- **Status:** Accepted
- **Date:** 2026-12-05 (Sprint 7, item 7)
- **README:** §15 D60 · §12 Sprint 7 (item 7) · later §5, §6, §7, §8.2, §8.5 and §11 in the item's PRs
- **Amends:** [ADR-057](057-the-ui-in-three-languages.md) (the cart for a new order moves from `sessionStorage` to the database; a change of a placed order in progress stays in `sessionStorage`)

## Context

Since #137 (D57) `CartStore` keeps the cart in this tab's `sessionStorage`, so the reload a language switch makes keeps it. It is still lost when the tab closes, when the student signs out, and on any other device: a student who fills a cart on a laptop finds nothing on a phone. The cart never reserves anything: stock is checked and taken only when the order is placed (R4), and choosing another day empties the cart. M1 asked on 5 Dec 2026 for the cart to be kept in the database, saved per student and menu day, as a new Sprint 7 item after the languages and before the passwords, and chose its shape that day.

## Decision

Chosen by M1 on 5 Dec 2026 (one cart per student and menu day, never holding portions, saved on every change, the change of a placed order kept in the browser), with the routes, the checks and the table recommended by Claude:

- **One cart per student and menu day**, for a **new order** only. It holds the dishes with their quantities and the chosen pickup window (or none). Choosing another day shows that day's cart instead of emptying the current one, so a student can fill several days and order each one before its cutoff.
- **A cart never holds portions or a window's place.** Saving it checks no stock and books nothing; the order checks both when it is placed (R3, R4), as today. A cart can therefore name more portions than are left; the UI still stops at the portions left, as now.
- **What saving checks** (planned rule R28; R25–R27 are D58's and D59's, R29 is D61's): the student is the signed-in account (R16); the day has a published menu (`DailyMenu.NotFound`, 404) whose orders are still open (R1, `Order.OrdersClosed`, 422); each dish is on that menu (`DailyMenu.ItemNotOnMenu`, 422); a chosen window is one of its slots (`PickupSlot.NotFound`, 422); quantities are whole numbers above 0 and a dish appears once (validation, 400). From D61 on, each dish's quantity stays within the order's limit (R29), so a saved cart is always one that can be placed but for stock.
- **Two routes, numbered 35 and 36**, for students only (D58's and D59's routes take the numbers after them):
  - **35 `GetCart`**: `GET /api/v1/cart?date=` answers **200** with `date`, `pickupStart` (or null) and `lines` (`menuItemId`, `quantity`); no cart, or a day whose orders have closed, answers the same with no lines and no window.
  - **36 `SaveCart`**: `PUT /api/v1/cart` (`date`, `pickupStart` or null, `lines`: the full cart) answers **204**. An empty `lines` with no window deletes the day's cart. The last save wins: two tabs saving at once keep the later one (no concurrency token).
- **When a cart goes:** placing the order (`PlaceOrder`) deletes that day's cart **in the same save**, so a refused order keeps it; each save deletes the student's carts for days before the canteen's today; deleting an account deletes its carts. Signing out **no longer empties** the cart: finding it again on the next sign-in is the point.
- **The UI saves as the student goes:** `CartStore` loads a day's cart with route 35 when the day opens and sends route 36 about half a second after the last change (one request for a burst of taps). The cart for a new order is no longer kept in `sessionStorage`.
- **A change of a placed order in progress (R20) stays in the browser:** the order itself is already in the database, and an unsaved change of it is short-lived. It stays in this tab's `sessionStorage` as D57 put it, so a language switch keeps it; another device does not see it, and saving or discarding the change ends it as today.
- **The table (M1's migration):** `Carts` with `Id`, `StudentId` (the account, deleted with it), `MenuDate`, `PickupStart` (nullable), the lines as a JSON column (`MenuItemId`, `Quantity`) and `UpdatedAt` (UTC, from `TimeProvider`); unique on (`StudentId`, `MenuDate`). The lines are read and written only with their cart, so they need no table of their own.

## Consequences

- A cart follows the student to every device and survives signing out, a closed tab and a reload; the language switch no longer needs storage for it.
- Every change of the cart is a request; the half-second wait keeps a burst of taps to one. A save that fails (the network, the cutoff passing) leaves the cart on the page as it is and says so; placing the order still decides.
- A cart may name a dish that has since sold out or been taken off the menu: the menu's numbers show it, and placing the order answers as today (`DailyMenu.SoldOut`, 409, recorded by R19 as before). `GetCart` returns the lines as saved; the UI shows only those still on the menu.
- Carts for past days are removed by the student's next save, not by a background job: a few rows may stay for a student who never comes back, which is harmless.
- New: the `Cart` aggregate in the domain, its repository and EF configuration, the `GetCart` and `SaveCart` slices, `PlaceOrder` deleting the day's cart, unit and integration tests, Postman requests, `CartStore` over the API, specs and an end-to-end flow (a cart filled, the student signed out and back in, the cart still there).
- Not done: a cart shared between students, a reminder for a cart left unordered, holding portions for a while (which would bring back the problem of one student blocking others).
