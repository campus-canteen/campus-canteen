# ADR-011: Students may order for a future date

- **Status:** Accepted
- **Date:** 2026-10-20 (Sprint 1)
- **README:** §15 D11 · R1 · §8.5

## Context

The brief says orders close at 10:00 "on the same day". It does not say whether a student may order for tomorrow or next week when that menu is already published.

## Decision

A student may order for **any date with a published menu**, until 10:00 local time on that date (R1). Cancelling follows the same cutoff (R2).

## Consequences

- After 10:00, today is closed but later days stay open; the UI lists the published menus from the canteen's today to 14 days ahead and marks a closed today.
- The cutoff is computed per menu date from `TimeProvider` and `Canteen:OrderCutoffLocal`, never from "today" alone.
