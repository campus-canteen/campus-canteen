# ADR-061: An order takes at most a share of each dish

- **Status:** Accepted
- **Date:** 2026-12-05 (Sprint 7, item 8)
- **README:** §15 D61 · §12 Sprint 7 (item 8) · later §5, §7, §8.5 and §11 in the item's PR

## Context

An order may hold any number of portions of a dish, as long as stock lasts (R4). R11 already limits a student to one active order per menu day, but that one order can take every portion left of a dish and cancel just before the cutoff (R2), giving them back when nobody else can order them any more. The question came up while D60 (the cart in the database) was being planned. M1 first chose to leave it open (5 Dec 2026), then reversed that the same day and asked for a limit, choosing its form, where its number is set and how it treats a change of order.

## Decision

Chosen by M1 on 5 Dec 2026 (a share of each dish, 20 %, in the canteen's settings, every save checked), with the rounding, the error code and the field on the menu recommended by Claude:

- **Planned rule R29: an order holds at most `max(1, floor(MaxShareOfDishPercent / 100 × PortionsTotal))` portions of each dish**, where `PortionsTotal` is the portions cooked for that dish on that day's menu. The share is `Canteen:MaxShareOfDishPercent`, **20** by default, in the canteen's settings next to the cutoff and the window capacity (1 to 100; anything else stops the API at start, as the other options do). With 20 %: 5 cooked allow 1, 10 allow 2, 40 allow 8. There is always at least one portion, so a small dish can still be ordered.
- **The domain computes it** (the menu entry knows its total) and both `PlaceOrder` and `UpdateOrder` check every line of the full list against it: `Order.TooManyPortions` (**422**), the dish and its limit in the `detail`. Under R20 the body of a change is the full new list, so a change must fit too; an order placed above the limit before R29 stays as it is until it is changed.
- **The limit follows the menu:** a manager who changes a dish's portions (R14) changes its limit; orders already placed are not touched.
- **The UI has no rule of its own:** `GetDailyMenu` (route 9) gains `maxPerOrder` on each dish, computed by the API, and the cart's *+* stops at the smaller of it and the portions left (and, while an order changes, the portions it already holds), with a line saying why. The cart in the database (D60, R28) checks the same limit when it is saved.

## Consequences

- One order can no longer empty a dish while more than one portion is cooked: with 20 %, at least five orders are needed to take it all. A late cancellation still gives back up to the order's share too late for others; M1 accepts that remainder.
- A student who orders for a friend still can, up to the share; for a small dish only one portion is allowed.
- Route 9's answer gains `maxPerOrder` per dish (no breaking change); the canteen settings gain one option; no migration.
- New: the rule in the domain, the error code in §7's mapping, unit and integration tests at the edges (at, above, the minimum of 1, a change above it, a menu whose portions change), Postman requests, the cart's *+* and specs.
- Not done: a limit per menu or per dish set by the manager, a limit across days, a limit on the whole order.

## Amendment (Q1, 6 Dec 2026)

Built in step Q1. `maxPerOrder` is on **every menu answer** (the shared `MenuEntryResponse` of routes 6 to 10), not on route 9 only: the student's menu and ticket read the menus of the coming days through route 8, so route 9 alone would never reach the cart. The rule, its number and its error code are as decided above.
