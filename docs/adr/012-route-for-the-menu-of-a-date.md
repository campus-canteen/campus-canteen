# ADR-012: Route for the menu of a date

- **Status:** Accepted
- **Date:** 2026-10-20 (Sprint 1)
- **README:** §15 D12 · §7

## Context

`GetDailyMenu` (the brief's slice: the menu of a date) and `GetDailyMenuById` (a CRUD slice) both read one daily menu. `GET /api/v1/daily-menus/{x}` cannot tell a date from an id cleanly.

## Decision

`GetDailyMenu` answers on `GET /api/v1/daily-menus/by-date/{date}`; `GetDailyMenuById` on `GET /api/v1/daily-menus/{id:guid}`.

## Consequences

- No route clash and no guessing by the shape of the value.
- A malformed id on the `{id:guid}` route is `404 Request.UnknownRoute`; a malformed date is `400 Request.Malformed` (README §7).
