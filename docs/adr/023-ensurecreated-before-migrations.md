# ADR-023: The database is created with EnsureCreated until migrations are needed

- **Status:** Accepted (amended 2026-11-23, Sprint 5: migrations replace `EnsureCreated`)
- **Date:** 2026-10-28 (Sprint 2)
- **README:** §15 D23 · §9.2

## Context

Sprint 2 moved storage to EF Core + SQLite. The schema was still changing every sprint, there was no real data to keep, and only M1 may create migrations (to avoid five people writing conflicting ones).

## Decision

The API calls `EnsureCreated` at startup (`EnsureDatabaseCreated()`); the integration tests create a fresh in-memory database the same way. Migrations, owned by M1, start when the schema has to evolve with data that must be kept.

## Consequences

- No migration exists yet. `EnsureCreated` never alters an existing database, so after a schema change everyone deletes their local `canteen.db` once, and the PR says so.
- Claude never runs `dotnet ef` (denied in `.claude/settings.json`); a model change is described in an issue or PR for M1.

## Amendment (Sprint 5): migrations

Accounts (D42) are the first schema change to data worth keeping, so migrations start now (Sprint 5 item 5, step B0 of `docs/plans/sprint-5-ui-overhaul-and-accounts.md`).

- The migrations live next to the `DbContext`, in `src/CampusCanteen.Infrastructure/Persistence/Migrations`. `MigrateDatabase()` (was `EnsureDatabaseCreated()`) calls `Database.Migrate()` at startup in the API and the Seed tool; the integration and end-to-end tests get their schema the same way, so every test runs the migrations.
- `dotnet ef` runs with the API as the startup project, which references `Microsoft.EntityFrameworkCore.Design` (design time only). `dotnet-ef` 10.0.12 is a local tool (`.config/dotnet-tools.json`), so everyone uses the version that matches EF Core. No design-time factory: the API's own DI builds the `DbContext`.
- Only M1 creates migrations; `dotnet ef` stays denied to Claude. The first one, `Initial`, is the Sprint 4 schema.
- EF Core refuses to migrate while the model has changes no migration covers, so a model change without its migration fails the API's start and the tests.
- A `canteen.db` created by `EnsureCreated` has no migration history, and `Migrate()` fails on it ("table already exists"): everyone deletes their local `canteen.db` once more, for the last time.
