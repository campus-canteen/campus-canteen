# ADR-005: Forecast the total first, per dish only as a stretch

- **Status:** Accepted
- **Date:** 2026-10-15 (Sprint 0)
- **README:** §15 D5 · §10.3

## Context

The brief allows a forecast "per dish or in total". SSA needs one continuous series. Menus change every day, so a dish's series has gaps on every day it is not served.

## Decision

`GetDemandForecast` forecasts the **total** portions per working day. A per-dish forecast is a stretch goal, taken only if time allows.

## Consequences

- One series with no gaps, which SSA handles and the baseline ("the same weekday last week") can always answer.
- The manager gets a total for the day and splits it between dishes; the forecast never sets stock on its own (R10).
