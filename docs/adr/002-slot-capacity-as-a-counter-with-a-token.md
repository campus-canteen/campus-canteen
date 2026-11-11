# ADR-002: Slot capacity as a counter with a concurrency token

- **Status:** Accepted
- **Date:** 2026-10-15 (Sprint 0)
- **README:** §15 D2 · R3 · §9.2

## Context

The brief: each 15-minute pickup window accepts at most N orders (R3). Counting the window's orders (`COUNT(*)`) before inserting has a race window: two requests both count N − 1 and both insert, so the window overshoots by one under load.

## Decision

Each `PickupSlot` keeps a `Booked` counter next to its `Capacity`. `DailyMenu.BookSlot` refuses a full slot (`PickupSlot.Full`, 409) and `ReleaseSlot` gives a place back. `PickupSlot` carries the same `Version` concurrency token as the dish entries ([ADR-014](014-version-token-maintained-by-ef-core.md)), so two bookings of the last place cannot both save.

## Consequences

- Slot capacity and stock (R4) are protected by one mechanism and proven by the same tests: two `DbContext`s booking the last place, and the parallel load test (§9.3).
- The counter follows the order's lifecycle: a cancel releases the place, a no-show does not (R8, [ADR-008](008-no-show-keeps-the-portions.md)).
- A slot with bookings cannot drop below `Booked` or be removed from its menu (R14).
