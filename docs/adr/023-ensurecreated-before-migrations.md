# ADR-023: The database is created with EnsureCreated until migrations are needed

- **Status:** Accepted
- **Date:** 2026-10-28 (Sprint 2)
- **README:** §15 D23 · §9.2

## Context

Sprint 2 moved storage to EF Core + SQLite. The schema was still changing every sprint, there was no real data to keep, and only M1 may create migrations (to avoid five people writing conflicting ones).

## Decision

The API calls `EnsureCreated` at startup (`EnsureDatabaseCreated()`); the integration tests create a fresh in-memory database the same way. Migrations, owned by M1, start when the schema has to evolve with data that must be kept.

## Consequences

- No migration exists yet. `EnsureCreated` never alters an existing database, so after a schema change everyone deletes their local `canteen.db` once, and the PR says so.
- Claude never runs `dotnet ef` (denied in `.claude/settings.json`); a model change is described in an issue or PR for M1.
