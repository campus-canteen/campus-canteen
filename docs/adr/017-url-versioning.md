# ADR-017: URL-segment versioning, and the brief's forecast route as an alias

- **Status:** Accepted
- **Date:** 2026-10-21 (Sprint 1)
- **README:** §15 D17 · §7
- **Amended by:** [ADR-053](053-student-email-verification.md) (one exception: route 20, `POST /api/v1/accounts/register`, is retired inside `/api/v1`, since its only clients are ours and move in the same pull request)

## Context

The API has clients (Postman, later the frontend) that must keep working when a contract changes. The brief names one route literally: `GET /api/menu/forecast?days=5`.

## Decision

Every route lives under `/api/v1`, mapped once in `Program.cs` as a route group. A breaking change to a route or a contract gets a new group (`/api/v2`) while `/api/v1` keeps working. The forecast also answers on the brief's own `GET /api/menu/forecast`, with the same endpoint method as `/api/v1/menu/forecast`.

## Consequences

- One place decides the version of every route.
- The brief's route is satisfied literally, with no second implementation to keep in step.
