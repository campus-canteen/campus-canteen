# ADR-004: One active order per student per day

- **Status:** Accepted
- **Date:** 2026-10-15 (Sprint 0)
- **README:** §15 D4 · R11 · §9.2

## Context

Without authentication ([ADR-010](010-student-identity-without-authentication.md)), nothing stops one student from placing many orders for the same day and taking a large share of the stock and the pickup places.

## Decision

A student has at most **one active** (not `Cancelled`) order per menu date (R11). `PlaceOrder` checks it (`IOrderRepository.HasActiveOrderAsync`, `409 Order.AlreadyExists`), and the database enforces it with a unique index on `Orders (StudentId, MenuDate)` filtered to orders that are not cancelled.

## Consequences

- The handler gives a clear error; the index stops two parallel requests that both pass the check, and the retry of [ADR-001](001-retry-once-on-a-concurrency-conflict.md) turns that race into `Order.AlreadyExists` too.
- A student who cancels may order again for the same day.
- The plan was a configuration flag, `Canteen:OneOrderPerStudentPerDay`. It is in `appsettings.json`, but no code reads it: R11 is always on, and a flag could not switch the index off anyway.
