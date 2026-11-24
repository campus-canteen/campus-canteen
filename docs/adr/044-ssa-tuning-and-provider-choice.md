# ADR-044: SSA tuning and the served provider

- **Status:** Accepted
- **Date:** 2026-11-24 (Sprint 5 Option A)
- **README:** §15 D44 · §10.4 · §10.6

## Context

Sprint 5 made SSA's window, series length and rank configurable and extended the Evaluate tool to sweep variants. The acceptance rule is that SSA may be served only when a tested variant beats the seasonal-naive baseline on both the original SYNTHETIC seed and a second seed with a held-out regime change.

The sweep tested 40 combinations on each of two 129-working-day SYNTHETIC histories: windows 5, 7, 10 and 14; series lengths 28 and 60; and automatic rank or ranks 2–5. Seed 42 retained the generator's exam dip in weeks 5–6. Seed 99 moved the 0.65 dip to weeks 22–23.

## Decision

Keep `Ai:Provider = Baseline` and keep the SSA defaults at window 10, series length 60 and automatic rank. No tested SSA variant beat seasonal-naive on either seed:

| SYNTHETIC history | Best SSA variant | SSA MAE | Baseline MAE |
| --- | --- | ---: | ---: |
| Seed 42, dip weeks 5–6 | `ssa-w10-s28-rauto` | 20.6 | 19.3 |
| Seed 99, dip weeks 22–23 | `ssa-w7-s28-rauto` | 78.8 | 64.0 |

The full per-variant, per-weekday results and reproduction commands are in README §10.6. `Ai:WindowSize`, `Ai:SeriesLength` and `Ai:Rank` remain configurable for further evaluation; the provider changes only when a variant meets the acceptance rule.

## Consequences

- The API continues to serve the seasonal-naive forecast by default; SSA remains available for local experiments and future evaluations.
- The result is evidence about the labelled SYNTHETIC data and is not a claim about real canteen demand.
- No migration or database schema change is needed.
