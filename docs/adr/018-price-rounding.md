# ADR-018: Prices are rounded to 2 decimals before the rule is checked

- **Status:** Accepted
- **Date:** 2026-10-21 (Sprint 1)
- **README:** §15 D18 · R12

## Context

A price is a `decimal` from the client. "Price > 0" (R12) could be checked before or after rounding, and the rounding mode decides values such as 2.345.

## Decision

`Price` rounds to 2 decimals, midpoint away from zero (2.345 → 2.35), and checks "price > 0" on the **rounded** value, so 0.004 is rejected.

## Consequences

- A stored price always has at most 2 decimals and is always positive.
- No price that rounds to 0.00 can be saved.
