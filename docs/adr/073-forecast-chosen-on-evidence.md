# ADR-073: The forecast served is chosen on evidence

- **Status:** Accepted
- **Date:** 2026-12-20 (Sprint 9, item 3; by M5 without asking M1 first; M1 reviewed it on 21 Dec 2026 and kept it with M5)
- **README:** §15 D73 · §10.6 · §10.10 · §7 route 69 · §6 UC-46 · §12 Sprint 9
- **Amends:** [D44](044-ssa-tuning-and-provider-choice.md) (who may be served) · [D52](052-forecast-accuracy.md) (what the manager sees of the evidence)

## Context

Since D44 the API serves the seasonal-naive baseline ("the same weekday last week"), because no SSA variant beat it on either SYNTHETIC seed over six weeks. Run 2 (§10.6) repeated the sweep over 20 weeks: the baseline still won on both seeds. It also showed where the baseline fails, a change of level: it copies the last week, so the week after a dip starts or ends is off by the whole dip. A model that looks at more than one past week of the same weekday might not copy a one-week dip.

Sprint 9 item 3 asked for three things: compare SSA, the baseline and one more seasonal model over the SYNTHETIC history; change the served model only if another wins on accuracy; and show the comparison on the Forecast page. D44's acceptance rule named SSA only, and D52 showed the manager one forecaster against the baseline, one day ahead.

## Decision

- **The third model is the seasonal median** (`SeasonalMedianForecaster`, `seasonal-median-<n>`): each step is the median of the same weekday over the last *n* finished weeks (5 by default since 21 Dec: run 3's best median; it was 3), its likely range the lowest and highest of those values. Evaluate compares it with `--median-weeks`.
- **The rule for being served:** a candidate (SSA, the median, or any model added later) replaces the baseline only if its overall MAE is lower than the baseline's over Evaluate's last **20 weeks** on **both** SYNTHETIC seeds (42, and 99 with the exam dip in weeks 22–23). Ties keep the baseline.
- **Run 3 (§10.6):** the best median, of five weeks, wins seed 42 (23.1 against 24.7) and loses seed 99 (32.1 against 28.2); SSA loses both, as in run 2. **The baseline stays served** (`Ai:Provider = Baseline`).
- **The evaluation is on the daily total.** The brief's question is the total, and the per-dish split (D45) shares out whichever total is served, so a per-dish comparison would only repeat the total's verdict with more noise.
- **The manager sees the evidence:** `GET /api/v1/menu/forecast/backtest?weeks=6` (route 69, UC-46, Manager only, 1–20 weeks) runs the same weekly backtest on the live history for the served forecaster, SSA with the API's settings, the median of 5 weeks and the baseline, each scored only on the weeks all of them forecast. The Forecast page draws it as *Which forecaster misses least*: each one's error, the weekly errors as lines or columns, a table and its CSV. It shows; it does not choose: a few weeks in which another candidate missed less change nothing, and the page says so.

## Consequences

- Serving the median would take code as well as evidence: `Ai:Provider` knows `Fake`, `MlNet` and `Baseline` only, so a median that wins on both seeds needs a `Median` value (with its weeks) in the same PR that switches to it.
- Nothing served changes now; the next candidate is judged by the same rule, so the choice cannot follow one lucky seed.
- `BacktestComparison` (in `CampusCanteen.Forecasting`) and `Backtest.Run` serve both Evaluate and the API, so the numbers on the page and in §10.6 come from one implementation (on seed 42, the route's 20 weeks gave run 3's numbers).
- A new route (69), a new error code (`Forecast.InvalidBacktestWeeks`, 400) and a new use case (UC-46); no table and no migration. The route is read-only and writes no `ForecastLogs` row (R10).
- The results are about SYNTHETIC data, whose demand is a weekly shape times noise and a slow trend: the baseline captures that by construction and the median lags the trend. Real orders may rank them differently, and the rule would then serve another.

## Rejected

- **Serve the median of five weeks:** it wins one seed only, by 1.6 portions a day, and loses the other by 3.9.
- **A per-dish evaluation:** see above; the dish split follows the total.
- **Let the page switch the served forecaster:** a configuration change from a few weeks of evidence would undo the rule; `Ai:Provider` stays a deployment setting.
