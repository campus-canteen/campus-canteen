# ADR-028: What GetDailyReport shows

- **Status:** Accepted
- **Date:** 2026-11-05 (Sprint 3)
- **README:** §15 D28 · UC-09 · §7

## Context

The brief: `GetDailyReport` is a projection of portions sold per dish, without loading entities. The kitchen also needs to know what is left to hand out and how the pickup slots filled.

## Decision

For one menu date (`GET /api/v1/reports/daily?date=`): every dish on the menu by name with its stock (`portionsTotal`, `portionsLeft`) and the portions ordered, split into still to collect, picked up and no-show; the day's totals; every pickup slot with capacity and bookings. Portions are counted by the demand rule ([ADR-006](006-what-counts-as-demand.md)): cancelled orders never count, no-shows do. No menu that day is `404 DailyMenu.NotFound`; no date is `400 DailyMenu.DateRequired`.

## Consequences

- The counting rule is one query, `DemandQueries.CountedLines`, that the forecast's daily series reuses, so the report and the forecast never disagree.
- `IDailyReportReader` reads with `AsNoTracking` and `Select` straight into records: no aggregate is materialised.
