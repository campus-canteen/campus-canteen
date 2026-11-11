# ADR-001: Retry once on a concurrency conflict

- **Status:** Accepted
- **Date:** 2026-10-15 (Sprint 0)
- **README:** §15 D1 · R5 · UC-04 (§6.3) · §9

## Context

When two students order the last portion of a dish, or the last place in a pickup slot, at the same moment, only one save can win: the other fails on the `Version` token ([ADR-014](014-version-token-maintained-by-ef-core.md)) with `Concurrency.Conflict`. The loser's tracked entities are now stale. Refusing at once would turn away a student whose order might have succeeded on fresh data (another dish, portions still left); retrying without limit could loop under load.

## Decision

`PlaceOrder` retries **once**. On `Concurrency.Conflict` it calls `IUnitOfWork.Reset()` (clears the change tracker), reloads through the repositories and runs again from the clock check (R1). If the second attempt also conflicts, the answer is `409 Concurrency.Conflict`. No other command retries.

## Consequences

- Most races end in a real answer: `201`, or `409 DailyMenu.SoldOut` / `PickupSlot.Full` read from fresh data.
- A student can lose twice and get `409 Concurrency.Conflict` while portions are left, so "every portion is sold" is not guaranteed by design. The load test asserts what is guaranteed (never oversold, stock never negative), not "exactly *k* × 201" (§9.3).
- The same retry turns a race between two orders of one student into `Order.AlreadyExists`: the unique index refuses the second save, and the retry finds the first order (R11, [ADR-004](004-one-active-order-per-student-per-day.md)).
- `IUnitOfWork` exposes `Reset()`; the handler fakes simulate it (`FakeUnitOfWork.OnReset`).
