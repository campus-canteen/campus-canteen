# ADR-037: One ForecastLogs row per forecast request

- **Status:** Accepted
- **Date:** 2026-11-10 (Sprint 4)
- **README:** §15 D37 · §10.8

## Context

The teacher asked, informally and optionally (for a paper he may write), for a record of the AI's requests, response times, models and the machines that ran them. Meeting every word of it with new models, tables or endpoints would add complexity the project does not need.

## Decision

Provide what the forecast already has: one row per forecast request in the `ForecastLogs` table, with the time, the request (`days`, the history range and length), the forecaster configured and the one that answered (with the fallback reason), the outcome, the total and model times (from `TimeProvider`), the forecast portions, and the machine (a label we choose in `Ai:HostLabel`, OS, architecture, CPU, cores, memory, .NET version). It is telemetry: written in its own scope outside the unit of work, and a failed write is a warning, never a failed forecast. No endpoint or screen: the table is exported when asked.

## Consequences

- The forecast stays read-only for menus, stock and orders (R10).
- The input is daily counts, no personal data, so logging it is allowed.
- `EfForecastLog` is the one repository-like class that saves on its own, because it is telemetry, not business state.
