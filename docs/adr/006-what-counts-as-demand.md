# ADR-006: What counts as demand

- **Status:** Accepted
- **Date:** 2026-10-15 (Sprint 0)
- **README:** §15 D6 · §10.3 · §8.4

## Context

The forecast learns from past demand, and the daily report shows what was sold. Both need one answer to "how many portions did that day need?", and each order status could be counted or not.

## Decision

Demand for a day is the portions of its orders with status `Placed`, `PickedUp` or `NoShow`. Cancelled orders do not count; no-shows do, because the food was cooked ([ADR-008](008-no-show-keeps-the-portions.md)). The rule is one Infrastructure query, `DemandQueries.CountedLines`, which both `GetDailyReport` ([ADR-028](028-what-the-daily-report-shows.md)) and the forecast's daily series start from.

## Consequences

- The report and the forecast always count the same way: a change to the rule changes both.
- Demand is censored when a dish sells out ("sold" is less than "wanted"); README §10.7 lists it as a known pitfall.
