# ADR-044: SSA tuning and the served provider

- **Status:** Accepted
- **Date:** 2026-11-24 (Sprint 5, item 3; by M5, rank re-run by M1)
- **README:** §15 D44 · §10.4 · §10.6
- **Amended by:** [D73](073-forecast-chosen-on-evidence.md) (20 Dec 2026): the rule for being served covers any candidate, over 20 weeks on both seeds

## Context

Run 1 (§10.6) found SSA with Spike A's settings (window 10, series 60, automatic rank) losing to the seasonal-naive baseline. Sprint 5 made SSA's window, series length and rank configurable and extended the Evaluate tool to sweep variants. The acceptance rule: SSA may be served only when a tested variant beats the baseline on both the original SYNTHETIC seed and a second seed with a held-out regime change.

The sweep ran on two 129-working-day SYNTHETIC histories: seed 42 with the generator's exam dip in weeks 5–6, and seed 99 with the 0.65 dip moved to weeks 22–23, inside the evaluated six weeks. It tried windows 5, 7, 10 and 14, series lengths 28 and 60, and the automatic rank or a fixed one.

Two things the first sweep showed, found while integrating it:

- **ML.NET ignores the rank** unless `ForecastBySsa` is also given `rankSelectionMethod: Fixed`; with its default (`Exact`) every rank forecast the same as the automatic one. With `Fixed`, ML.NET needs the rank **below** the window.
- **The series length has no effect**: it is the buffer for observations fed after training, and we fit on the whole history at every request and feed nothing (D36).

## Decision

- `Ai:WindowSize`, `Ai:SeriesLength` and `Ai:Rank` are API settings, validated at startup (window ≥ 2, series length above the window, rank from 1 to the window minus 1, history at least 2 × window + 1). With a rank the forecaster asks for `Fixed` rank selection; without one, ML.NET's default `Exact`, as before.
- Keep the defaults (window 10, series 60, automatic rank) and `Ai:Provider = Baseline`. No variant beat the baseline on either seed (MAE, portions a day):

| SYNTHETIC history | Closest SSA variant | SSA MAE | Baseline MAE |
| --- | --- | ---: | ---: |
| Seed 42, dip weeks 5–6 | `ssa-w10-s60-rauto` | 20.6 | 19.3 |
| Seed 99, dip weeks 22–23 | `ssa-w7-s60-r4` | 73.4 | 64.0 |

All results and the commands to reproduce them are in README §10.6.

## Consequences

- The API keeps serving the seasonal-naive forecast by default; SSA stays available (`Ai__Provider=MlNet`) for experiments, and the provider changes only when a variant meets the acceptance rule.
- A test proves a fixed rank changes the forecast, so a setting ML.NET silently ignores cannot pass again.
- The result is about the labelled SYNTHETIC data, whose demand is a weekly shape the baseline captures by construction; it is not a claim about real canteen demand.
- No migration or schema change.

## Amended by D73 (Sprint 9)

The acceptance rule now names any candidate, not SSA alone: SSA, the seasonal median added by D73, or a later model replaces the baseline only if it beats it over Evaluate's last 20 weeks on both SYNTHETIC seeds. Run 3 (§10.6) kept the baseline. The settings above and this ADR's results stand.
