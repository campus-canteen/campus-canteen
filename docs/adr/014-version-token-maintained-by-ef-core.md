# ADR-014: The Version token is maintained by EF Core

- **Status:** Accepted (extended to `Order` in Sprint 4)
- **Date:** 2026-10-20 (Sprint 1)
- **README:** §15 D14 · R4 · R5 · §9.2

## Context

The brief's hard rule uses a `Version` on the menu entry: of two students ordering the last portion, one gets a 409. SQL Server can generate such a token (`rowversion`); the EF Core SQLite provider cannot (database-generated concurrency tokens are not supported). Writing it by hand in the domain would leak persistence into it and is easy to forget.

## Decision

`Version` is a `Guid` **shadow property**, `.IsConcurrencyToken()`, that does not exist in the domain classes. `CampusCanteenDbContext.SaveChangesAsync` gives every `Added` or `Modified` entity of those types a new `Guid` before saving (`StampVersions()`); EF Core adds `AND Version = @original` to each `UPDATE`, and 0 rows affected becomes `Concurrency.Conflict` (409) in the unit of work.

It is on:
- `DailyMenuEntry` (portions, R4) and `PickupSlot` (bookings, R3): counters a race could overshoot;
- `Order` (since Sprint 4, after the Sprint 3 review): two status transitions that both read `Placed`, a cancel and a pickup, must not both save.

`MenuItem` has none: two edits of a dish are last-write-wins.

## Consequences

- One token per dish entry and per slot, not per menu, so orders for different dishes never block each other.
- Proven by two-`DbContext` tests (last portion, last slot place, cancel against pickup) and the load test (§9.3).
- Every new aggregate is asked: can two requests read the same state and both make a change that is valid alone but wrong together? If yes, it gets a token and a test (`efcore-sqlite-repositories` skill).
