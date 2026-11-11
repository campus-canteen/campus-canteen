# ADR-021: Every entity creates its own time-ordered id

- **Status:** Accepted
- **Date:** 2026-10-28 (Sprint 2, teacher feedback on Sprint 1)
- **README:** §15 D21 · §4 · §12 (Sprint 2 feedback)

## Context

The teacher's Sprint 1 feedback: ids were not initialised correctly. `MenuItem`'s id was created by the endpoint and passed in, while the other entities created their own, and every id was a random v4 GUID (`Guid.NewGuid()`), which fragments database indexes. EF Core also treats a client-set `Guid` key as "already saved", so a new child added to a loaded menu would be sent as an `UPDATE` and fail.

## Decision

Every entity creates its id **inside its own factory** with `Guid.CreateVersion7()` (time-ordered). No factory takes an id, and nothing outside `CampusCanteen.Domain` creates an entity id. Every EF Core key is mapped with `ValueGeneratedNever()`.

## Consequences

- One rule for every entity; `MenuItem.IdRequired` disappeared.
- Ids sort by creation time, which keeps indexes compact.
- A new dish or slot added to a loaded menu is inserted, not updated.
- `Guid.NewGuid()` remains only for the `Version` token ([ADR-014](014-version-token-maintained-by-ef-core.md)).
