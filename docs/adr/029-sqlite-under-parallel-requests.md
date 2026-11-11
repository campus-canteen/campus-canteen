# ADR-029: SQLite under parallel requests: no connection pooling

- **Status:** Accepted
- **Date:** 2026-11-05 (Sprint 3, Spike B)
- **README:** §15 D29 · §9.2 · §9.3

## Context

The load test (20 students, 5 portions, at once) passed alone but, run with the whole suite, answered now and then with a **500** (3 of 13 full runs): `SQLite Error 5` while Microsoft.Data.Sqlite reset a **pooled** connection on its way back to the pool. The data was never wrong, but a 500 is not an acceptable answer. WAL journal mode was tried and failed more often (1 run in 20).

## Decision

Every SQLite connection is opened through `UseCanteenSqlite`, which sets `Pooling=False`: each `DbContext` gets its own connection, opened and closed for real, in SQLite's default journal mode. A write that finds the database locked is retried by Microsoft.Data.Sqlite for up to 30 s. WAL is not used.

## Consequences

- After the change, 15 full test runs (600 load runs) had no 500.
- Opening connections costs a little; at a canteen's load it does not matter.
- Code and tests always use `UseCanteenSqlite`, never `UseSqlite` directly (`efcore-sqlite-repositories` skill).
- The load test runs on a file database, as `canteen.db` does, and on shared-cache in-memory SQLite.
