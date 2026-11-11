# ADR-009: Commit the trained model file

- **Status:** Superseded by [ADR-036](036-fit-ssa-on-fresh-data-in-every-request.md)
- **Date:** 2026-10-15 (Sprint 0)
- **README:** §15 D9

## Context

The first plan had a Train tool that fitted SSA on the history and saved `demand-model.zip` for the API to load. The question was whether to commit that file or build it in CI.

## Decision

Commit the small model trained on synthetic data, with its data hash and parameters in `models/README.md`.

## Consequences

Never built. In Sprint 4 the Train tool and the model file were dropped: an SSA model forecasts the days right after its own training data, so a saved model is stale as soon as a working day passes. The API fits SSA on fresh data in every request instead ([ADR-036](036-fit-ssa-on-fresh-data-in-every-request.md)).
