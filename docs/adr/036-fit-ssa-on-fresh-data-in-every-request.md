# ADR-036: Fit SSA on fresh data in every request, no Train tool

- **Status:** Accepted (supersedes [ADR-009](009-commit-the-trained-model.md))
- **Date:** 2026-11-10 (Sprint 4)
- **README:** §15 D36 · §8.3 · §10

## Context

Our plan had a Train tool that fitted SSA once and saved `models/demand-model.zip` for the API to load ([ADR-009](009-commit-the-trained-model.md)). An SSA model forecasts the days right after its own training data, so a saved model labels old days as the next ones: it is stale as soon as a working day passes since it was trained, and the kitchen would plan from old demand. Spike A measured fitting at about 1 ms. The Train tool was ours, copied from the brief's general AI architecture and CampusMarket's price model; the brief's CampusCanteen section asks for SSA, a seed script, the endpoint and the evaluation against the baseline, not a Train tool.

## Decision

`GetDemandForecast` reads the current daily series and fits `ForecastBySsa` **inside every request**, so the forecast always starts from the latest finished working day. There is no Train tool and no model file. Nothing is kept between requests: each one fits its own model and creates its own prediction engine.

## Consequences

- A forecast is never stale; `historyTo` in the response shows the last day it used.
- No model file to commit, version or rebuild in CI.
- The Evaluate tool backtests the same forecaster classes the API uses, fitted the same way.
