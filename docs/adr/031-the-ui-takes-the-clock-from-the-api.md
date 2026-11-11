# ADR-031: The UI takes "today" and the cutoff from the API

- **Status:** Accepted
- **Date:** 2026-11-10 (Sprint 4)
- **README:** §15 D31 · §7 (`GetCanteenSettings`) · §8.5

## Context

The first frontend hardcoded the 10:00 cutoff and used the browser's clock, partly in UTC. Changing `Canteen:OrderCutoffLocal` to test after 10:00 changed the API but not the UI, and a browser in another time zone saw the wrong canteen day.

## Decision

A read-only slice, `GetCanteenSettings` (`GET /api/v1/canteen/settings`, a query over `CanteenClock`), returns the time zone, `orderCutoffLocal`, the canteen's `today` and `todayOrdersClosed`. The UI takes all of them from it and never uses the browser's clock or a hardcoded cutoff for a canteen date.

## Consequences

- One clock for the API and the UI: a changed cutoff (the `http-late-cutoff` launch profile, `Canteen__OrderCutoffLocal`) changes both.
- Frontend specs fake the settings response instead of the clock, and the end-to-end tests run the API with a `00:00` cutoff, so they pass at any hour.
