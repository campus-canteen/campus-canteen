# ADR-008: A no-show does not return portions

- **Status:** Accepted
- **Date:** 2026-10-15 (Sprint 0)
- **README:** §15 D8 · R6 · R8

## Context

An order not collected is marked `NoShow` after its pickup window ended (R6). Its portions could go back to stock, like a cancelled order's.

## Decision

`MarkNoShow` keeps the portions and the slot place taken. Only `CancelOrder`, before the cutoff, gives them back (R8).

## Consequences

- Stock reflects what was cooked: the food of a no-show was prepared and cannot be sold again after the window.
- No-shows count as demand ([ADR-006](006-what-counts-as-demand.md)) and appear on their own line in the daily report ([ADR-028](028-what-the-daily-report-shows.md)).
