# ADR-013: Repositories report a missing item or a duplicate as a Result

- **Status:** Accepted
- **Date:** 2026-10-20 (Sprint 1)
- **README:** §15 D13 · §8.1

## Context

Sprint 1 asked that a missing item never crash the app, "null or a result type, used consistently". Sprint 2 replaces the store, and no slice may change when it does.

## Decision

Every repository method returns `Result` / `Result<T>`: `NotFound` for a missing item, `Conflict` for a duplicate id (`<Aggregate>.DuplicateId`) or a rule the store enforces (`DailyMenu.AlreadyPublished`). Never `null`, never an exception for an expected failure. The interfaces are `async` with a `CancellationToken` from the start.

## Consequences

- Handlers pass a repository's error straight through, and `ErrorHttpMapping` turns it into the right status.
- The in-memory store of Sprint 1 and EF Core + SQLite of Sprint 2 honour one contract, and so do the hand-written test fakes.
- An interface's XML docs promise only what the mapping can detect ([ADR-014](014-version-token-maintained-by-ef-core.md)).
