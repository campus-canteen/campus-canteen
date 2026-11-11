# ADR-019: No isolation in the Sprint 1 in-memory repositories

- **Status:** Superseded in Sprint 2 (the in-memory store was removed; [ADR-014](014-version-token-maintained-by-ef-core.md), [ADR-023](023-ensurecreated-before-migrations.md))
- **Date:** 2026-10-21 (Sprint 1)
- **README:** §15 D19

## Context

Sprint 1 required in-memory repositories over a `ConcurrentDictionary<Guid, T>`, registered as Singletons. A `GetById` could return the stored instance or a copy, and that choice decides what a concurrent reader sees.

## Decision

None: `GetById` returns the stored instance and the endpoint changes it in place, so `Update` only confirms the item still exists. `DailyMenu.Update` swaps in new lists instead of clearing the old ones, so a concurrent read never sees a half-updated menu. Real isolation and R5 were left to EF Core in Sprint 2.

## Consequences

Accepted for one sprint. It made the order of steps in a handler matter: a change applied before a rejected check stayed applied, the bug the `cqrs` skill's rule 1 now prevents (`PROMPTS.md`, before/after 1). Since Sprint 2 every request has its own `DbContext`, and the `Version` token handles concurrent writes.
