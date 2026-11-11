# ADR-035: SSA parameters, and when the forecast falls back

- **Status:** Accepted
- **Date:** 2026-11-10 (Sprint 4, Spike A)
- **README:** §15 D35 · §10.4 · §16

## Context

The brief did not verify that ML.NET runs on .NET 10, nor how much history SSA needs. Spike A found that `Microsoft.ML` and `Microsoft.ML.TimeSeries` **5.0.1** run on .NET 10 (x64; their Intel MKL dependency ships for x64 only), that ML.NET refuses `trainSize` ≤ 2 × `windowSize`, and that it checks the **parameter, not the data**: with a large `trainSize` and only 5–20 real days it "trains" and forecasts 0 portions with a zero-width interval. A window of 5 forecast a flat line on the SYNTHETIC history; a window of 10 followed the weekly pattern.

## Decision

`ForecastBySsa` with `windowSize` 10 (two working weeks), `seriesLength` 60, `trainSize` = the real history length, `horizon` 5, `confidenceLevel` 0.95. The forecaster counts the real working-day series itself and serves the seasonal-naive baseline ("the same weekday last week") when it has 20 days or fewer, or when ML.NET fails to load.

## Consequences

- At least 21 working days of history for SSA; the baseline needs 5. With less than 5, the answer is `422 Forecast.NotEnoughHistory`.
- The response says which forecaster answered (`"mode": "ml"` or `"baseline"`), so a fallback is never hidden.
- An ARM64 machine without MKL still gets a forecast, from the baseline.
