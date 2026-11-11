# ADR-004: One active order per student per day

- **Status:** Accepted (amended 2026-11-11, Sprint 4: the unread config flag removed)
- **Date:** 2026-10-15 (Sprint 0)
- **README:** §15 D4 · R11 · §9.2

## Context

Without authentication ([ADR-010](010-student-identity-without-authentication.md)), nothing stops one student from placing many orders for the same day and taking a large share of the stock and the pickup places.

## Decision

A student has at most **one active** (not `Cancelled`) order per menu date (R11). `PlaceOrder` checks it (`IOrderRepository.HasActiveOrderAsync`, `409 Order.AlreadyExists`), and the database enforces it with a unique index on `Orders (StudentId, MenuDate)` filtered to orders that are not cancelled.

## Consequences

- The handler gives a clear error; the index stops two parallel requests that both pass the check, and the retry of [ADR-001](001-retry-once-on-a-concurrency-conflict.md) turns that race into `Order.AlreadyExists` too.
- A student who cancels may order again for the same day.
- R11 is always on. The plan had a configuration flag, `Canteen:OneOrderPerStudentPerDay`, but no code ever read it, and a flag could not switch the index off: keeping it would promise something the system cannot do. It was removed from `appsettings.json` on 11 Nov 2026.
